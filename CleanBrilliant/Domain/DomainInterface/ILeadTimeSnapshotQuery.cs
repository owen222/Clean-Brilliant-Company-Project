using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Interfaces
{
    public interface ILeadTimeSnapshotQuery
    {
        Task<int> InsertAsync(LeadTimeSnapshot snapshot);
        Task<IEnumerable<LeadTimeSnapshot>> FindByProductAsync(int productId);
        Task<IEnumerable<LeadTimeSnapshot>> FindByDateRangeAsync(DateTime start, DateTime end);
        Task<int> DeleteOlderThanAsync(DateTime date);
    }
}