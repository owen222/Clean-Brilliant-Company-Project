using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IInventoryMovementSnapshotMapper
    {
        Task<InventoryMovementSnapshot?> FindById(int snapshotId);
        Task<List<InventoryMovementSnapshot>> FindByProductAndPeriod(int productId, DateOnly start, DateOnly end);
        Task<List<InventoryMovementSnapshot>> FindByMovementCategory(MovementCategory category, DateOnly start);
        Task<List<InventoryMovementSnapshot>> FindByPeriod(DateOnly start, DateOnly end);
        Task<int> Insert(InventoryMovementSnapshot snapshot);
        Task Update(InventoryMovementSnapshot snapshot);
        Task Delete(int snapshotId);
    }
}
