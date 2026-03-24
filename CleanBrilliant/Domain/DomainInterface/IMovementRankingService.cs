using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using CleanBrilliant.DTO;
using ProductRankingEntryDto = CleanBrilliant.DTO.ProductRankingEntry;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IMovementRankingService
    {
        Task<List<ProductRankingEntryDto>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntryDto>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntryDto>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntryDto>> RankSnapshots(
            IReadOnlyList<InventoryMovementSnapshot> snapshots,
            DateRange dateRange,
            MovementFilter filter,
            int n);
    }
}
