using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using CleanBrilliant.DTO;
using ProductRankingEntryDto = CleanBrilliant.DTO.ProductRankingEntry;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IInventoryMovementAnalysisService
    {
        Task<(DateRange Range, bool Generated, List<InventoryMovementSnapshot> Snapshots)> GenerateSnapshots(DateRange? dateRange = null);
        Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)> GetSnapshots(DateRange? dateRange = null);
        Task<(DateOnly AsOf, List<(Product Product, MovementCategory MovementCategory, int DaysSinceLastOutbound)> Recommendations)> GetClearanceRecommendations(DateOnly? asOf, int limit);
        Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopFastMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n);
        Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopSlowMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n);
        Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopNonMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n);
    }
}
