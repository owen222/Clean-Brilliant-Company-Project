using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using Npgsql;

namespace CleanBrilliant.Data.Mappers
{
    public sealed class InventoryMovementSnapshotMapper : IInventoryMovementSnapshotMapper
    {
        private const string TableName = "clean_brilliant_company.inventory_movement_snapshot";
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(20);

        private readonly NpgsqlDataSource _dataSource;
        private readonly Dictionary<int, InventoryMovementSnapshot> _cache = new();

        public InventoryMovementSnapshotMapper(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<InventoryMovementSnapshot?> FindById(int snapshotId)
        {
            if (_cache.TryGetValue(snapshotId, out var cachedSnapshot))
                return cachedSnapshot;

            const string sql = $@"
                SELECT snapshot_id,
                       product_id,
                       period_start,
                       period_end,
                       total_outbound_qty,
                       sales_velocity,
                       days_in_stock,
                       movement_category::text AS movement_category_text,
                       generated_at
                FROM {TableName}
                WHERE snapshot_id = @snapshotId;";

            try
            {
                var snapshots = await QuerySnapshots(
                    sql,
                    cmd => cmd.Parameters.AddWithValue("snapshotId", snapshotId));
                var snapshot = snapshots.FirstOrDefault();
                CacheSnapshot(snapshot);
                return snapshot;
            }
            catch
            {
                return TryGetCachedSnapshot(snapshotId);
            }
        }

        public async Task<List<InventoryMovementSnapshot>> FindByProductAndPeriod(int productId, DateOnly start, DateOnly end)
        {
            const string sql = $@"
                SELECT snapshot_id,
                       product_id,
                       period_start,
                       period_end,
                       total_outbound_qty,
                       sales_velocity,
                       days_in_stock,
                       movement_category::text AS movement_category_text,
                       generated_at
                FROM {TableName}
                WHERE product_id = @productId
                  AND period_start = @start
                  AND period_end = @end
                ORDER BY generated_at DESC;";

            try
            {
                var snapshots = await QuerySnapshots(sql, cmd =>
                {
                    cmd.Parameters.AddWithValue("productId", productId);
                    cmd.Parameters.AddWithValue("start", start);
                    cmd.Parameters.AddWithValue("end", end);
                });

                CacheSnapshots(snapshots);
                return snapshots;
            }
            catch
            {
                return _cache.Values
                    .Where(item => item.ProductId == productId
                        && item.PeriodStart == start
                        && item.PeriodEnd == end)
                    .OrderByDescending(item => item.GeneratedAt)
                    .ToList();
            }
        }

        public async Task<List<InventoryMovementSnapshot>> FindByMovementCategory(MovementCategory category, DateOnly start)
        {
            const string sql = $@"
                SELECT snapshot_id,
                       product_id,
                       period_start,
                       period_end,
                       total_outbound_qty,
                       sales_velocity,
                       days_in_stock,
                       movement_category::text AS movement_category_text,
                       generated_at
                FROM {TableName}
                WHERE movement_category = CAST(@category AS clean_brilliant_company.movement_category)
                  AND period_start >= @start
                ORDER BY generated_at DESC;";

            try
            {
                var snapshots = await QuerySnapshots(sql, cmd =>
                {
                    cmd.Parameters.AddWithValue("category", category.ToString());
                    cmd.Parameters.AddWithValue("start", start);
                });

                CacheSnapshots(snapshots);
                return snapshots;
            }
            catch
            {
                return _cache.Values
                    .Where(item => item.MovementCategory == category
                        && item.PeriodStart >= start)
                    .OrderByDescending(item => item.GeneratedAt)
                    .ToList();
            }
        }

        public async Task<List<InventoryMovementSnapshot>> FindByPeriod(DateOnly start, DateOnly end)
        {
            const string sql = $@"
                SELECT snapshot_id,
                       product_id,
                       period_start,
                       period_end,
                       total_outbound_qty,
                       sales_velocity,
                       days_in_stock,
                       movement_category::text AS movement_category_text,
                       generated_at
                FROM {TableName}
                WHERE period_start = @start
                  AND period_end = @end
                ORDER BY product_id;";

            try
            {
                var snapshots = await QuerySnapshots(sql, cmd =>
                {
                    cmd.Parameters.AddWithValue("start", start);
                    cmd.Parameters.AddWithValue("end", end);
                });

                CacheSnapshots(snapshots);
                return snapshots;
            }
            catch
            {
                return _cache.Values
                    .Where(item => item.PeriodStart == start
                        && item.PeriodEnd == end)
                    .OrderBy(item => item.ProductId)
                    .ToList();
            }
        }

        public async Task<List<(DateRange Range, int SnapshotCount, DateTime LatestGeneratedAt)>> ListAvailablePeriods()
        {
            const string sql = $@"
                SELECT period_start,
                       period_end,
                       COUNT(DISTINCT product_id) AS snapshot_count,
                       MAX(generated_at) AS latest_generated_at
                FROM {TableName}
                GROUP BY period_start, period_end
                ORDER BY period_end DESC, latest_generated_at DESC;";

            try
            {
                using var cts = new CancellationTokenSource(OperationTimeout);
                await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;

                await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
                var periods = new List<(DateRange Range, int SnapshotCount, DateTime LatestGeneratedAt)>();

                while (await reader.ReadAsync(cts.Token))
                {
                    periods.Add((
                        Range: new DateRange(ReadDateOnly(reader, 0), ReadDateOnly(reader, 1)),
                        SnapshotCount: reader.GetInt32(2),
                        LatestGeneratedAt: reader.GetDateTime(3)));
                }

                return periods;
            }
            catch
            {
                return _cache.Values
                    .GroupBy(item => new { item.PeriodStart, item.PeriodEnd })
                    .Select(group => (
                        Range: new DateRange(group.Key.PeriodStart, group.Key.PeriodEnd),
                        SnapshotCount: group.Select(item => item.ProductId).Distinct().Count(),
                        LatestGeneratedAt: group.Max(item => item.GeneratedAt)))
                    .OrderByDescending(item => item.Range.EndDate)
                    .ThenByDescending(item => item.LatestGeneratedAt)
                    .ToList();
            }
        }

        public async Task<int> Insert(InventoryMovementSnapshot snapshot)
        {
            const string sql = $@"
                INSERT INTO {TableName} (
                    product_id,
                    period_start,
                    period_end,
                    total_outbound_qty,
                    sales_velocity,
                    days_in_stock,
                    movement_category,
                    generated_at
                )
                VALUES (
                    @productId,
                    @periodStart,
                    @periodEnd,
                    @totalOutboundQty,
                    @salesVelocity,
                    @daysInStock,
                    CAST(@movementCategory AS clean_brilliant_company.movement_category),
                    @generatedAt
                )
                RETURNING snapshot_id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            BindSnapshotParameters(cmd, snapshot);

            var result = await cmd.ExecuteScalarAsync(cts.Token);
            var snapshotId = Convert.ToInt32(result);
            snapshot.SetInventorySnapshotId(snapshotId);
            CacheSnapshot(snapshot);
            return snapshotId;
        }

        public async Task SaveBatch(IReadOnlyList<InventoryMovementSnapshot> snapshots)
        {
            if (snapshots.Count == 0)
                return;

            const string insertSql = $@"
                INSERT INTO {TableName} (
                    product_id,
                    period_start,
                    period_end,
                    total_outbound_qty,
                    sales_velocity,
                    days_in_stock,
                    movement_category,
                    generated_at
                )
                VALUES (
                    @productId,
                    @periodStart,
                    @periodEnd,
                    @totalOutboundQty,
                    @salesVelocity,
                    @daysInStock,
                    CAST(@movementCategory AS clean_brilliant_company.movement_category),
                    @generatedAt
                )
                RETURNING snapshot_id;";

            const string updateSql = $@"
                UPDATE {TableName}
                SET product_id = @productId,
                    period_start = @periodStart,
                    period_end = @periodEnd,
                    total_outbound_qty = @totalOutboundQty,
                    sales_velocity = @salesVelocity,
                    days_in_stock = @daysInStock,
                    movement_category = CAST(@movementCategory AS clean_brilliant_company.movement_category),
                    generated_at = @generatedAt
                WHERE snapshot_id = @snapshotId;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            foreach (var snapshot in snapshots)
            {
                if (snapshot.InventorySnapshotId > 0)
                {
                    await using var updateCmd = new NpgsqlCommand(updateSql, conn);
                    updateCmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
                    BindSnapshotParameters(updateCmd, snapshot);
                    updateCmd.Parameters.AddWithValue("snapshotId", snapshot.InventorySnapshotId);
                    await updateCmd.ExecuteNonQueryAsync(cts.Token);
                }
                else
                {
                    await using var insertCmd = new NpgsqlCommand(insertSql, conn);
                    insertCmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
                    BindSnapshotParameters(insertCmd, snapshot);
                    var result = await insertCmd.ExecuteScalarAsync(cts.Token);
                    snapshot.SetInventorySnapshotId(Convert.ToInt32(result));
                }

                CacheSnapshot(snapshot);
            }
        }

        public async Task Update(InventoryMovementSnapshot snapshot)
        {
            const string sql = $@"
                UPDATE {TableName}
                SET product_id = @productId,
                    period_start = @periodStart,
                    period_end = @periodEnd,
                    total_outbound_qty = @totalOutboundQty,
                    sales_velocity = @salesVelocity,
                    days_in_stock = @daysInStock,
                    movement_category = CAST(@movementCategory AS clean_brilliant_company.movement_category),
                    generated_at = @generatedAt
                WHERE snapshot_id = @snapshotId;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            BindSnapshotParameters(cmd, snapshot);
            cmd.Parameters.AddWithValue("snapshotId", snapshot.InventorySnapshotId);

            await cmd.ExecuteNonQueryAsync(cts.Token);
            CacheSnapshot(snapshot);
        }

        public async Task Delete(int snapshotId)
        {
            const string sql = $@"DELETE FROM {TableName} WHERE snapshot_id = @snapshotId;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("snapshotId", snapshotId);
            await cmd.ExecuteNonQueryAsync(cts.Token);

            _cache.Remove(snapshotId);
        }

        private async Task<List<InventoryMovementSnapshot>> QuerySnapshots(string sql, Action<NpgsqlCommand>? bindParameters)
        {
            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            bindParameters?.Invoke(cmd);

            await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
            var snapshots = new List<InventoryMovementSnapshot>();

            while (await reader.ReadAsync(cts.Token))
            {
                snapshots.Add(MapSnapshot(reader));
            }

            return snapshots;
        }

        private static InventoryMovementSnapshot MapSnapshot(NpgsqlDataReader reader)
        {
            var movementCategory = Enum.Parse<MovementCategory>(reader.GetString(7), ignoreCase: false);

            return new InventoryMovementSnapshot(
                productId: reader.GetInt32(1),
                periodStart: ReadDateOnly(reader, 2),
                periodEnd: ReadDateOnly(reader, 3),
                totalOutboundQty: reader.GetInt32(4),
                salesVelocity: reader.GetDecimal(5),
                daysInStock: reader.GetInt32(6),
                daysSinceLastOutbound: reader.GetInt32(6),
                movementCategory: movementCategory,
                generatedAt: reader.GetDateTime(8),
                inventorySnapshotId: reader.GetInt32(0));
        }

        private static DateOnly ReadDateOnly(NpgsqlDataReader reader, int ordinal)
        {
            return reader.GetFieldValue<DateOnly>(ordinal);
        }

        private static void BindSnapshotParameters(NpgsqlCommand cmd, InventoryMovementSnapshot snapshot)
        {
            cmd.Parameters.AddWithValue("productId", snapshot.ProductId);
            cmd.Parameters.AddWithValue("periodStart", snapshot.PeriodStart);
            cmd.Parameters.AddWithValue("periodEnd", snapshot.PeriodEnd);
            cmd.Parameters.AddWithValue("totalOutboundQty", snapshot.TotalOutboundQty);
            cmd.Parameters.AddWithValue("salesVelocity", snapshot.SalesVelocity);
            cmd.Parameters.AddWithValue("daysInStock", snapshot.DaysInStock);
            cmd.Parameters.AddWithValue("movementCategory", snapshot.MovementCategory.ToString());
            cmd.Parameters.AddWithValue("generatedAt", snapshot.GeneratedAt);
        }

        private void CacheSnapshots(IEnumerable<InventoryMovementSnapshot> snapshots)
        {
            foreach (var snapshot in snapshots)
            {
                CacheSnapshot(snapshot);
            }
        }

        private void CacheSnapshot(InventoryMovementSnapshot? snapshot)
        {
            if (snapshot is null || snapshot.InventorySnapshotId <= 0)
                return;

            _cache[snapshot.InventorySnapshotId] = snapshot;
        }

        private InventoryMovementSnapshot? TryGetCachedSnapshot(int snapshotId)
        {
            return _cache.TryGetValue(snapshotId, out var cachedSnapshot) ? cachedSnapshot : null;
        }
    }
}
