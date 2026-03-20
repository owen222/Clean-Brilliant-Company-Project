using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using NpgsqlTypes;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementSnapshotService : IMovementSnapshotService
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(12);

        private readonly IInventoryMovementMetrics _movementMetrics;
        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;
        private readonly ProductManager _productManager;
        private readonly NpgsqlDataSource _dataSource;

        public MovementSnapshotService(
            IInventoryMovementMetrics movementMetrics,
            IInventoryMovementSnapshotMapper snapshotMapper,
            ProductManager productManager,
            NpgsqlDataSource dataSource)
        {
            _movementMetrics = movementMetrics;
            _snapshotMapper = snapshotMapper;
            _productManager = productManager;
            _dataSource = dataSource;
        }

        public async Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange)
        {
            _ = dateRange.InclusiveDayCount;

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            var stockedProductIds = await LoadStockedProductIds(conn, cts.Token);

            if (stockedProductIds.Count == 0)
                return new List<InventoryMovementSnapshot>();

            var outboundTotalsByProductId = await LoadOutboundTotals(conn, stockedProductIds, dateRange.StartDate, dateRange.EndDate, cts.Token);
            var daysInStockByProductId = await LoadDaysInStock(conn, stockedProductIds, dateRange.EndDate, cts.Token);

            if (daysInStockByProductId.Count == 0)
                return new List<InventoryMovementSnapshot>();

            var daysSinceLastOutboundByProductId = await LoadDaysSinceLastOutbound(
                conn,
                daysInStockByProductId.Keys.OrderBy(productId => productId).ToList(),
                dateRange.EndDate,
                daysInStockByProductId,
                cts.Token);

            var preparedSnapshots = new List<InventoryMovementSnapshot>();

            foreach (var productId in stockedProductIds)
            {
                if (!daysInStockByProductId.TryGetValue(productId, out var daysInStock) || daysInStock <= 0)
                    continue;

                var totalOutboundQty = outboundTotalsByProductId.TryGetValue(productId, out var outboundQty)
                    ? outboundQty
                    : 0;
                var salesVelocity = decimal.Divide(totalOutboundQty, dateRange.InclusiveDayCount);
                var daysSinceLastOutbound = daysSinceLastOutboundByProductId.TryGetValue(productId, out var daysWithoutMovement)
                    ? daysWithoutMovement
                    : daysInStock;
                var movementCategory = ClassifyMovement(daysSinceLastOutbound);
                var snapshot = new InventoryMovementSnapshot(
                    productId,
                    dateRange.StartDate,
                    dateRange.EndDate,
                    totalOutboundQty,
                    salesVelocity,
                    daysInStock,
                    movementCategory);

                preparedSnapshots.Add(snapshot);
            }

            await UpsertSnapshots(conn, preparedSnapshots, cts.Token);

            return preparedSnapshots;
        }

        public async Task<List<Product>> RecommendClearanceProducts(DateOnly asOf, int limit)
        {
            if (limit <= 0)
                return new List<Product>();

            var dateRange = new DateRange(asOf.AddDays(-89), asOf);
            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);

            if (snapshots.Count == 0)
                return new List<Product>();

            var candidateSnapshots = snapshots
                .Where(snapshot => snapshot.MovementCategory != MovementCategory.FAST)
                .GroupBy(snapshot => snapshot.ProductId)
                .Select(group => group
                    .OrderByDescending(snapshot => snapshot.GeneratedAt)
                    .First())
                .ToList();

            var rankedCandidates = new List<(int ProductId, MovementCategory MovementCategory, int DaysSinceLastOutbound, int DaysInStock)>();

            foreach (var snapshot in candidateSnapshots)
            {
                rankedCandidates.Add((
                    snapshot.ProductId,
                    snapshot.MovementCategory,
                    snapshot.DaysInStock,
                    snapshot.DaysInStock));
            }

            if (rankedCandidates.Count == 0)
                return new List<Product>();

            var selectedCandidates = rankedCandidates
                .OrderBy(candidate => candidate.MovementCategory == MovementCategory.NON_MOVING ? 0 : 1)
                .ThenByDescending(candidate => candidate.DaysSinceLastOutbound)
                .ThenByDescending(candidate => candidate.DaysInStock)
                .ThenBy(candidate => candidate.ProductId)
                .Take(limit)
                .ToList();

            Dictionary<int, Product> productsById;
            try
            {
                productsById = (await _productManager.ListProducts())
                    .ToDictionary(product => product.ProductId);
            }
            catch
            {
                productsById = new Dictionary<int, Product>();
            }

            return selectedCandidates
                .Select(candidate => productsById.TryGetValue(candidate.ProductId, out var product)
                    ? product
                    : CreatePlaceholderProduct(candidate.ProductId))
                .ToList();
        }

        private static MovementCategory ClassifyMovement(int daysSinceLastOutbound)
        {
            if (daysSinceLastOutbound >= 90)
                return MovementCategory.NON_MOVING;

            if (daysSinceLastOutbound >= 30)
                return MovementCategory.SLOW;

            return MovementCategory.FAST;
        }

        private static async Task<Dictionary<int, int>> LoadOutboundTotals(
            NpgsqlConnection conn,
            IReadOnlyList<int> productIds,
            DateOnly startDate,
            DateOnly endDate,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT product_id,
                       COALESCE(SUM(ABS(qty_change)), 0) AS total_outbound_qty
                FROM transactions
                WHERE product_id = ANY(@productIds)
                  AND qty_change < 0
                  AND txn_datetime::date >= @startDate
                  AND txn_datetime::date <= @endDate
                GROUP BY product_id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.Add("productIds", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = productIds.ToArray();
            cmd.Parameters.Add("startDate", NpgsqlDbType.Date).Value = startDate;
            cmd.Parameters.Add("endDate", NpgsqlDbType.Date).Value = endDate;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            var outboundTotalsByProductId = new Dictionary<int, int>();

            while (await reader.ReadAsync(cancellationToken))
            {
                outboundTotalsByProductId[reader.GetInt32(0)] = Convert.ToInt32(reader.GetValue(1));
            }

            return outboundTotalsByProductId;
        }

        private static async Task<List<int>> LoadStockedProductIds(NpgsqlConnection conn, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT product_id
                FROM product_batch
                GROUP BY product_id
                HAVING COALESCE(SUM(quantity), 0) > 0
                ORDER BY product_id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            var stockedProductIds = new List<int>();

            while (await reader.ReadAsync(cancellationToken))
            {
                stockedProductIds.Add(reader.GetInt32(0));
            }

            return stockedProductIds;
        }

        private static async Task<Dictionary<int, int>> LoadDaysInStock(
            NpgsqlConnection conn,
            IReadOnlyList<int> productIds,
            DateOnly asOf,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT product_id,
                       MIN(received_date::date) AS oldest_received_date
                FROM product_batch
                WHERE product_id = ANY(@productIds)
                  AND quantity > 0
                  AND received_date::date <= @asOf
                GROUP BY product_id;";

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.Add("productIds", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = productIds.ToArray();
            cmd.Parameters.Add("asOf", NpgsqlDbType.Date).Value = asOf;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            var daysInStockByProductId = new Dictionary<int, int>();

            while (await reader.ReadAsync(cancellationToken))
            {
                if (reader.IsDBNull(1))
                    continue;

                var oldestReceivedDate = reader.GetFieldValue<DateOnly>(1);
                daysInStockByProductId[reader.GetInt32(0)] = Math.Max(0, asOf.DayNumber - oldestReceivedDate.DayNumber);
            }

            return daysInStockByProductId;
        }

        private static async Task<Dictionary<int, int>> LoadDaysSinceLastOutbound(
            NpgsqlConnection conn,
            IReadOnlyList<int> productIds,
            DateOnly asOf,
            IReadOnlyDictionary<int, int> daysInStockByProductId,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT product_id,
                       MAX(txn_datetime::date) AS latest_outbound_date
                FROM transactions
                WHERE product_id = ANY(@productIds)
                  AND qty_change < 0
                  AND txn_datetime::date <= @asOf
                GROUP BY product_id;";

            var daysSinceLastOutboundByProductId = daysInStockByProductId
                .ToDictionary(entry => entry.Key, entry => entry.Value);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.Add("productIds", NpgsqlDbType.Array | NpgsqlDbType.Integer).Value = productIds.ToArray();
            cmd.Parameters.Add("asOf", NpgsqlDbType.Date).Value = asOf;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                if (reader.IsDBNull(1))
                    continue;

                var latestOutboundDate = reader.GetFieldValue<DateOnly>(1);
                daysSinceLastOutboundByProductId[reader.GetInt32(0)] = Math.Max(0, asOf.DayNumber - latestOutboundDate.DayNumber);
            }

            return daysSinceLastOutboundByProductId;
        }

        private static async Task UpsertSnapshots(
            NpgsqlConnection conn,
            IReadOnlyList<InventoryMovementSnapshot> snapshots,
            CancellationToken cancellationToken)
        {
            if (snapshots.Count == 0)
                return;

            await using var transaction = await conn.BeginTransactionAsync(cancellationToken);
            var existingSnapshotIdsByProductId = await LoadExistingSnapshotIds(
                conn,
                transaction,
                snapshots[0].PeriodStart,
                snapshots[0].PeriodEnd,
                cancellationToken);

            foreach (var snapshot in snapshots)
            {
                if (existingSnapshotIdsByProductId.TryGetValue(snapshot.ProductId, out var snapshotId))
                {
                    snapshot.SetInventorySnapshotId(snapshotId);
                    await UpdateSnapshot(conn, transaction, snapshot, cancellationToken);
                    continue;
                }

                snapshot.SetInventorySnapshotId(await InsertSnapshot(conn, transaction, snapshot, cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);
        }

        private static async Task<Dictionary<int, int>> LoadExistingSnapshotIds(
            NpgsqlConnection conn,
            NpgsqlTransaction transaction,
            DateOnly periodStart,
            DateOnly periodEnd,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT DISTINCT ON (product_id)
                       snapshot_id,
                       product_id
                FROM clean_brilliant_company.inventory_movement_snapshot
                WHERE period_start = @periodStart
                  AND period_end = @periodEnd
                ORDER BY product_id, generated_at DESC, snapshot_id DESC;";

            await using var cmd = new NpgsqlCommand(sql, conn, transaction);
            cmd.Parameters.Add("periodStart", NpgsqlDbType.Date).Value = periodStart;
            cmd.Parameters.Add("periodEnd", NpgsqlDbType.Date).Value = periodEnd;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            var existingSnapshotIdsByProductId = new Dictionary<int, int>();

            while (await reader.ReadAsync(cancellationToken))
            {
                existingSnapshotIdsByProductId[reader.GetInt32(1)] = reader.GetInt32(0);
            }

            return existingSnapshotIdsByProductId;
        }

        private static async Task<int> InsertSnapshot(
            NpgsqlConnection conn,
            NpgsqlTransaction transaction,
            InventoryMovementSnapshot snapshot,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                INSERT INTO clean_brilliant_company.inventory_movement_snapshot (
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

            await using var cmd = new NpgsqlCommand(sql, conn, transaction);
            BindSnapshotParameters(cmd, snapshot);
            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return Convert.ToInt32(result);
        }

        private static async Task UpdateSnapshot(
            NpgsqlConnection conn,
            NpgsqlTransaction transaction,
            InventoryMovementSnapshot snapshot,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                UPDATE clean_brilliant_company.inventory_movement_snapshot
                SET total_outbound_qty = @totalOutboundQty,
                    sales_velocity = @salesVelocity,
                    days_in_stock = @daysInStock,
                    movement_category = CAST(@movementCategory AS clean_brilliant_company.movement_category),
                    generated_at = @generatedAt
                WHERE snapshot_id = @snapshotId;";

            await using var cmd = new NpgsqlCommand(sql, conn, transaction);
            BindSnapshotParameters(cmd, snapshot);
            cmd.Parameters.Add("snapshotId", NpgsqlDbType.Integer).Value = snapshot.InventorySnapshotId;
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }

        private static void BindSnapshotParameters(NpgsqlCommand cmd, InventoryMovementSnapshot snapshot)
        {
            cmd.Parameters.Add("productId", NpgsqlDbType.Integer).Value = snapshot.ProductId;
            cmd.Parameters.Add("periodStart", NpgsqlDbType.Date).Value = snapshot.PeriodStart;
            cmd.Parameters.Add("periodEnd", NpgsqlDbType.Date).Value = snapshot.PeriodEnd;
            cmd.Parameters.Add("totalOutboundQty", NpgsqlDbType.Integer).Value = snapshot.TotalOutboundQty;
            cmd.Parameters.Add("salesVelocity", NpgsqlDbType.Numeric).Value = snapshot.SalesVelocity;
            cmd.Parameters.Add("daysInStock", NpgsqlDbType.Integer).Value = snapshot.DaysInStock;
            cmd.Parameters.Add("movementCategory", NpgsqlDbType.Text).Value = snapshot.MovementCategory.ToString();
            cmd.Parameters.Add("generatedAt", NpgsqlDbType.Timestamp).Value = NormalizeTimestamp(snapshot.GeneratedAt);
        }

        private static DateTime NormalizeTimestamp(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        }

        private static int DecimalToInt(decimal value)
        {
            return decimal.ToInt32(decimal.Round(value, 0, MidpointRounding.AwayFromZero));
        }

        private static Product CreatePlaceholderProduct(int productId)
        {
            return new Product(
                productId,
                $"Product {productId}",
                string.Empty,
                0,
                0m,
                0,
                string.Empty,
                0m,
                0m);
        }
    }
}
