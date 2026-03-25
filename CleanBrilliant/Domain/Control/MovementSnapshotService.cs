using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementSnapshotService : IMovementSnapshotService
    {
        private readonly IInventoryMovementMetrics _movementMetrics;
        private readonly IStockQuery _stockQuery;
        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;

        public MovementSnapshotService(
            IInventoryMovementMetrics movementMetrics,
            IStockQuery stockQuery,
            IInventoryMovementSnapshotMapper snapshotMapper)
        {
            _movementMetrics = movementMetrics;
            _stockQuery = stockQuery;
            _snapshotMapper = snapshotMapper;
        }

        public async Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange)
        {
            _ = dateRange.InclusiveDayCount;

            var stockedProductIds = await _movementMetrics.ListStockedProductIds(dateRange.EndDate);
            if (stockedProductIds.Count == 0)
                return new List<InventoryMovementSnapshot>();

            var generatedAt = DateTime.UtcNow;
            var snapshots = new List<InventoryMovementSnapshot>();
            var currentStockByProductId = await LoadCurrentStockLevels(stockedProductIds);
            var existingSnapshotsByProductId = (await _snapshotMapper.FindByPeriod(
                    dateRange.StartDate,
                    dateRange.EndDate))
                .GroupBy(item => item.ProductId)
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderByDescending(item => item.GeneratedAt).First());

            foreach (var productId in stockedProductIds.OrderBy(id => id))
            {
                var metrics = await _movementMetrics.ComputeSnapshotMetrics(productId, dateRange.StartDate, dateRange.EndDate);
                var currentStock = currentStockByProductId.TryGetValue(productId, out var stockLevel)
                    ? stockLevel
                    : 0;
                var snapshot = new InventoryMovementSnapshot(
                    productId: productId,
                    periodStart: dateRange.StartDate,
                    periodEnd: dateRange.EndDate,
                    totalOutboundQty: metrics.TotalOutboundQty,
                    salesVelocity: metrics.SalesVelocity,
                    daysInStock: metrics.DaysInStock,
                    daysSinceLastOutbound: metrics.DaysSinceLastOutbound,
                    movementCategory: ClassifyMovement(metrics.DaysSinceLastOutbound),
                    generatedAt: generatedAt);
                snapshot.SetCurrentStock(currentStock);
                snapshot.SetLastOutboundDate(metrics.LastOutboundDate);

                if (existingSnapshotsByProductId.TryGetValue(productId, out var existingSnapshot))
                {
                    snapshot.SetInventorySnapshotId(existingSnapshot.InventorySnapshotId);
                }

                snapshots.Add(snapshot);
            }

            await _snapshotMapper.SaveBatch(snapshots);

            return snapshots;
        }

        public Task<List<InventoryMovementSnapshot>> GetSnapshots(DateRange dateRange)
        {
            return LoadSnapshotsWithMovementMetrics(dateRange);
        }

        public async Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)?> GetPreferredSnapshots()
        {
            var stockedProductCount = (await _movementMetrics.ListStockedProductIds(DateOnly.FromDateTime(DateTime.Today))).Count;
            var periods = await _snapshotMapper.ListAvailablePeriods();
            if (periods.Count == 0)
                return null;

            var preferredPeriod = periods
                .OrderBy(period => stockedProductCount > 0 && period.SnapshotCount >= stockedProductCount ? 0 : 1)
                .ThenByDescending(period => period.Range.EndDate)
                .ThenByDescending(period => period.LatestGeneratedAt)
                .FirstOrDefault();

            var snapshots = await LoadSnapshotsWithMovementMetrics(
                preferredPeriod.Range);

            return (preferredPeriod.Range, snapshots);
        }

        private async Task<List<InventoryMovementSnapshot>> LoadSnapshotsWithMovementMetrics(DateRange dateRange)
        {
            var snapshots = await _snapshotMapper.FindByPeriod(
                dateRange.StartDate,
                dateRange.EndDate);

            var currentStockByProductId = await LoadCurrentStockLevels(snapshots.Select(snapshot => snapshot.ProductId));
            var canRefreshDerivedFields = true;

            foreach (var snapshot in snapshots)
            {
                if (currentStockByProductId.TryGetValue(snapshot.ProductId, out var currentStock))
                {
                    snapshot.SetCurrentStock(currentStock);
                }

                if (!canRefreshDerivedFields)
                    continue;

                try
                {
                    await RefreshDerivedSnapshotFields(snapshot, currentStockByProductId);
                }
                catch
                {
                    canRefreshDerivedFields = false;
                }
            }

            return snapshots;
        }

        private async Task RefreshDerivedSnapshotFields(
            InventoryMovementSnapshot snapshot,
            IReadOnlyDictionary<int, int> currentStockByProductId)
        {
            var metrics = await _movementMetrics.ComputeSnapshotMetrics(
                snapshot.ProductId,
                snapshot.PeriodStart,
                snapshot.PeriodEnd);
            var currentStock = currentStockByProductId.TryGetValue(snapshot.ProductId, out var stockLevel)
                ? stockLevel
                : 0;

            snapshot.SetTotalOutboundQty(metrics.TotalOutboundQty);
            snapshot.SetSalesVelocity(metrics.SalesVelocity);
            snapshot.SetDaysInStock(metrics.DaysInStock);
            snapshot.SetDaysSinceLastOutbound(metrics.DaysSinceLastOutbound);
            snapshot.SetCurrentStock(currentStock);
            snapshot.SetLastOutboundDate(metrics.LastOutboundDate);
            snapshot.SetMovementCategory(ClassifyMovement(metrics.DaysSinceLastOutbound));
        }

        private async Task<IReadOnlyDictionary<int, int>> LoadCurrentStockLevels(IEnumerable<int> productIds)
        {
            var uniqueProductIds = productIds
                .Where(productId => productId > 0)
                .Distinct()
                .ToArray();

            if (uniqueProductIds.Length == 0)
                return new Dictionary<int, int>();

            try
            {
                var allLevels = await _stockQuery.GetAllCurrentStockLevel();
                return uniqueProductIds
                    .Where(allLevels.ContainsKey)
                    .ToDictionary(productId => productId, productId => allLevels[productId]);
            }
            catch
            {
                var fallbackLevels = new Dictionary<int, int>();

                foreach (var productId in uniqueProductIds)
                {
                    try
                    {
                        fallbackLevels[productId] = await _stockQuery.GetProductCurrentStockLevel(productId);
                    }
                    catch
                    {
                    }
                }

                return fallbackLevels;
            }
        }

        private static MovementCategory ClassifyMovement(int daysSinceLastOutbound)
        {
            if (daysSinceLastOutbound >= 90)
                return MovementCategory.NON_MOVING;

            if (daysSinceLastOutbound >= 30)
                return MovementCategory.SLOW;

            return MovementCategory.FAST;
        }
    }
}
