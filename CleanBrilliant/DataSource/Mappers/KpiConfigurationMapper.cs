using CleanBrilliantProject.Data.Ef;
using CleanBrilliant.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using CleanBrilliant.Domain.BoundaryInterface;

namespace CleanBrilliant.Data
{
    public class KpiConfigurationMapper : IKpiConfigurationMapper
    {
        private readonly AppDbContext _context;

        public KpiConfigurationMapper(AppDbContext context)
        {
            _context = context;
        }

        public async Task<int> InsertAsync(KpiConfiguration kpi)
        {
            _context.KpiConfigurations.Add(kpi);
            await _context.SaveChangesAsync();
            return kpi.ConfigId;
        }

        public async Task<KpiConfiguration?> FindByIdAsync(int id)
        {
            return await _context.KpiConfigurations
                .FirstOrDefaultAsync(k => k.ConfigId == id);
        }

        public async Task<List<KpiConfiguration>> FindAllAsync()
        {
            return await _context.KpiConfigurations.ToListAsync();
        }

        public async Task<List<KpiConfiguration>> GetActiveAsync()
        {
            return await _context.KpiConfigurations
                .Where(k => k.IsActive)
                .OrderBy(k => k.DashboardPosition)
                .ToListAsync();
        }

        public async Task<KpiConfiguration?> GetByDashboardPositionAsync(int position)
        {
            return await _context.KpiConfigurations
                .FirstOrDefaultAsync(k => k.DashboardPosition == position);
        }

        public async Task<int> DeleteAsync(int id)
        {
            var kpi = await _context.KpiConfigurations.FindAsync(id);
            if (kpi == null)
                return 0;

            _context.KpiConfigurations.Remove(kpi);
            return await _context.SaveChangesAsync();
        }

        public async Task<int> CountAsync()
        {
            return await _context.KpiConfigurations.CountAsync();
        }
    }
}