using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ILeadTimeSnapshotMapper
    {
        Task<int> InsertAsync(LeadTimeSnapshot snapshot);
        Task<List<LeadTimeSnapshot>> FindByProductAsync(int productId);
        Task<List<LeadTimeSnapshot>> FindByDateRangeAsync(DateTime start, DateTime end);
        Task<int> DeleteOlderThanAsync(DateTime date);
    }
}