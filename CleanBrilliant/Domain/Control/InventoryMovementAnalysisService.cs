using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Control
{
    public sealed class InventoryMovementAnalysisService : IInventoryMovementAnalysisService
    {
        private readonly IInventoryMovementMetrics _movementMetrics;
        private readonly IMovementSnapshotService _movementSnapshotService;
        private readonly IMovementRankingService _movementRankingService;

        public InventoryMovementAnalysisService(
            IInventoryMovementMetrics movementMetrics,
            IMovementSnapshotService movementSnapshotService,
            IMovementRankingService movementRankingService)
        {
            _movementMetrics = movementMetrics;
            _movementSnapshotService = movementSnapshotService;
            _movementRankingService = movementRankingService;
        }

        public Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf)
        {
            return _movementMetrics.DaysSinceLastOutbound(productId, asOf);
        }

        public Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange)
        {
            return _movementSnapshotService.GenerateMovementSnapshots(dateRange);
        }

        public Task<List<Product>> RecommendClearanceProducts(DateOnly asOf, int limit)
        {
            return _movementSnapshotService.RecommendClearanceProducts(asOf, limit);
        }

        public Task<List<ProductRankingEntry>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return _movementRankingService.GetTopFastMoving(dateRange, filter, n);
        }

        public Task<List<ProductRankingEntry>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return _movementRankingService.GetTopSlowMoving(dateRange, filter, n);
        }

        public Task<List<ProductRankingEntry>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            return _movementRankingService.GetTopNonMoving(dateRange, filter, n);
        }
    }
}
