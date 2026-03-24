using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IForecastMapper
    {
        Task<List<Forecast>> FindAllAsync();
        Task<int> CountAsync();
        Task<Forecast?> FindByProductAsync(int productId);
        Task<List<Forecast>> FindExpiringForecastsAsync(DateTime before);
        Task<int> InsertAsync(Forecast forecast);
        Task UpdateAsync(Forecast forecast);
        Task<int> DeleteAllAsync();
        Task<int> ArchiveOldForecastsAsync(DateTime before);
    }
}