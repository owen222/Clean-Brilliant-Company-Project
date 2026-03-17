using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Interfaces
{
    public interface IForecastQuery
    {
        Task<Forecast> FindByProductAsync(int productId);
        Task<IEnumerable<Forecast>> FindExpiringForecastsAsync(DateTime before);
        Task<int> InsertAsync(Forecast forecast);
        Task UpdateAsync(Forecast forecast);
        Task<int> ArchiveOldForecastsAsync(DateTime before);
    }
}