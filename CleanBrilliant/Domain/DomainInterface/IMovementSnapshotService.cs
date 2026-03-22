using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IMovementSnapshotService
    {
        Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange);
        Task<List<Product>> RecommendClearanceProducts(DateOnly asOf, int limit);
    }
}
