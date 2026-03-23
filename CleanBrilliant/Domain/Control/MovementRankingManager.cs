using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using NpgsqlTypes;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementRankingManager : IMovementRankingService
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(8);

        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;
        private readonly ProductManager _productManager;
        private readonly NpgsqlDataSource _dataSource;

        public MovementRankingManager(
            IInventoryMovementSnapshotMapper snapshotMapper,
            ProductManager productManager,
            NpgsqlDataSource dataSource)
        {
            _snapshotMapper = snapshotMapper;
            _productManager = productManager;
            _dataSource = dataSource;
        }

        public Task<List<ProductRankingEntry>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return BuildRankings(dateRange, filter, MovementCategory.FAST, n);
        }

        public Task<List<ProductRankingEntry>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return BuildRankings(dateRange, filter, MovementCategory.SLOW, n);
        }

        public Task<List<ProductRankingEntry>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return BuildRankings(dateRange, filter, MovementCategory.NON_MOVING, n);
        }

        private async Task<List<ProductRankingEntry>> BuildRankings(
            DateRange dateRange,
            MovementFilter filter,
            MovementCategory targetCategory,
            int n)
        {
            if (n <= 0)
                return new List<ProductRankingEntry>();

            _ = dateRange.InclusiveDayCount;

            var effectiveFilter = new MovementFilter
            {
                Category = targetCategory,
                MinVelocity = filter.MinVelocity,
                MaxVelocity = filter.MaxVelocity,
                StartDate = filter.StartDate,
                EndDate = filter.EndDate
            };

            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);
            var latestSnapshots = snapshots
                .GroupBy(snapshot => snapshot.ProductId)
                .Select(group => group
                    .OrderByDescending(snapshot => snapshot.GeneratedAt)
                    .First())
                .ToList();

            var daysInStockByProductId = latestSnapshots
                .ToDictionary(snapshot => snapshot.ProductId, snapshot => snapshot.DaysInStock);
            var daysSinceLastOutboundByProductId = daysInStockByProductId;

            if (latestSnapshots.Count > 0)
            {
                try
                {
                    using var cts = new CancellationTokenSource(OperationTimeout);
                    await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
                    daysSinceLastOutboundByProductId = await LoadDaysSinceLastOutbound(
                        conn,
                        latestSnapshots.Select(snapshot => snapshot.ProductId).OrderBy(productId => productId).ToList(),
                        dateRange.EndDate,
                        daysInStockByProductId,
                        cts.Token);
                }
                catch
                {
                    daysSinceLastOutboundByProductId = daysInStockByProductId;
                }
            }

            Dictionary<int, string> productNamesById;
            try
            {
                productNamesById = (await _productManager.ListProducts())
                    .GroupBy(product => product.ProductId)
                    .ToDictionary(group => group.Key, group => group.First().Name);
            }
            catch
            {
                productNamesById = new Dictionary<int, string>();
            }

            var rankingData = new List<(InventoryMovementSnapshot Snapshot, int DaysSinceLastOutbound, string ProductName)>();

            foreach (var snapshot in latestSnapshots)
            {
                if (snapshot.MovementCategory != effectiveFilter.Category)
                    continue;

                if (snapshot.PeriodStart < effectiveFilter.StartDate || snapshot.PeriodEnd > effectiveFilter.EndDate)
                    continue;

                if (snapshot.SalesVelocity < effectiveFilter.MinVelocity || snapshot.SalesVelocity > effectiveFilter.MaxVelocity)
                    continue;

                var daysSinceLastOutbound = daysSinceLastOutboundByProductId.TryGetValue(snapshot.ProductId, out var daysWithoutMovement)
                    ? daysWithoutMovement
                    : snapshot.DaysInStock;

                rankingData.Add((
                    snapshot,
                    daysSinceLastOutbound,
                    productNamesById.TryGetValue(snapshot.ProductId, out var productName)
                        ? productName
                        : $"Product {snapshot.ProductId}"
                ));
            }

            var ordered = targetCategory == MovementCategory.FAST
                ? rankingData
                    .OrderByDescending(item => item.Snapshot.SalesVelocity)
                    .ThenByDescending(item => item.Snapshot.TotalOutboundQty)
                    .ThenBy(item => item.Snapshot.ProductId)
                : rankingData
                    .OrderByDescending(item => item.DaysSinceLastOutbound)
                    .ThenByDescending(item => item.Snapshot.DaysInStock)
                    .ThenBy(item => item.Snapshot.ProductId);

            return ordered
                .Take(n)
                .Select((item, index) => new ProductRankingEntry
                {
                    ProductId = item.Snapshot.ProductId,
                    ProductName = item.ProductName,
                    SalesVelocity = item.Snapshot.SalesVelocity,
                    DaysInStock = item.Snapshot.DaysInStock,
                    MovementCategory = item.Snapshot.MovementCategory,
                    Rank = index + 1,
                    DaysSinceLastOutbound = item.DaysSinceLastOutbound
                })
                .ToList();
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
    }
}
