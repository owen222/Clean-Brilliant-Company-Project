using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.DTO
{
    public class ExecutiveDashboardResponseDto
    {
        public DashboardSummaryDto Summary { get; set; } = new();
        public List<KpiConfiguration> ActiveKpis { get; set; } = new();
    }
}