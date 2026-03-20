using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IInventoryMovementAnalysisService
    {
        Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf);
        Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange);
        Task<List<Product>> RecommendClearanceProducts(DateOnly asOf, int limit);
        Task<List<ProductRankingEntry>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntry>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntry>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n);
    }
}
