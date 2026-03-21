using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IKpiConfigurationMapper
    {
        Task<int> InsertAsync(KpiConfiguration kpi);
        Task<KpiConfiguration?> FindByIdAsync(int id);
        Task<List<KpiConfiguration>> FindAllAsync();
        Task<List<KpiConfiguration>> GetActiveAsync();
        Task<KpiConfiguration?> GetByDashboardPositionAsync(int position);
        Task<int> DeleteAsync(int id);
        Task<int> CountAsync();
    }
}