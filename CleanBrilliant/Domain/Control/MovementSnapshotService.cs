using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementSnapshotService : IMovementSnapshotService
    {
        private readonly IInventoryMovementMetrics _movementMetrics;
        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;

        public MovementSnapshotService(
            IInventoryMovementMetrics movementMetrics,
            IInventoryMovementSnapshotMapper snapshotMapper)
        {
            _movementMetrics = movementMetrics;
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

            foreach (var productId in stockedProductIds.OrderBy(id => id))
            {
                var salesVelocity = await _movementMetrics.ComputeSalesVelocity(productId, dateRange.StartDate, dateRange.EndDate);
                var daysInStock = await _movementMetrics.ComputeDaysInStock(productId, dateRange.EndDate);
                var daysSinceLastOutbound = await _movementMetrics.DaysSinceLastOutbound(productId, dateRange.EndDate);
                var totalOutboundQty = Convert.ToInt32(decimal.Round(
                    salesVelocity * dateRange.InclusiveDayCount,
                    0,
                    MidpointRounding.AwayFromZero));
                var snapshot = new InventoryMovementSnapshot(
                    productId: productId,
                    periodStart: dateRange.StartDate,
                    periodEnd: dateRange.EndDate,
                    totalOutboundQty: totalOutboundQty,
                    salesVelocity: salesVelocity,
                    daysInStock: daysInStock,
                    daysSinceLastOutbound: daysSinceLastOutbound,
                    movementCategory: ClassifyMovement(daysSinceLastOutbound),
                    generatedAt: generatedAt);

                var existingSnapshots = await _snapshotMapper.FindByProductAndPeriod(
                    productId,
                    dateRange.StartDate,
                    dateRange.EndDate);
                var existingSnapshot = existingSnapshots
                    .OrderByDescending(item => item.GeneratedAt)
                    .FirstOrDefault();

                if (existingSnapshot is not null)
                {
                    snapshot.SetInventorySnapshotId(existingSnapshot.InventorySnapshotId);
                    await _snapshotMapper.Update(snapshot);
                }
                else
                {
                    snapshot.SetInventorySnapshotId(await _snapshotMapper.Insert(snapshot));
                }

                snapshots.Add(snapshot);
            }

            return snapshots;
        }

        public Task<List<InventoryMovementSnapshot>> GetSnapshots(DateRange dateRange)
        {
            return _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);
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

            var snapshots = await _snapshotMapper.FindByPeriod(
                preferredPeriod.Range.StartDate,
                preferredPeriod.Range.EndDate);

            return (preferredPeriod.Range, snapshots);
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
