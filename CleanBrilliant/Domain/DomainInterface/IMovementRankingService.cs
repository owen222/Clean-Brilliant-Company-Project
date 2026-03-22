using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IMovementRankingService
    {
        Task<List<ProductRankingEntry>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntry>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n);
        Task<List<ProductRankingEntry>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n);
    }
}
