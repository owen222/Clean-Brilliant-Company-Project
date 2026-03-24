using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IMovementSnapshotService
    {
        Task<List<InventoryMovementSnapshot>> GenerateMovementSnapshots(DateRange dateRange);
        Task<List<InventoryMovementSnapshot>> GetSnapshots(DateRange dateRange);
        Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)?> GetPreferredSnapshots();
    }
}
