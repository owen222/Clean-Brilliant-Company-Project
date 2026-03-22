using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.DTO
{
    public class ExecutiveDashboardResponseDto
    {
        public DashboardSummaryDto Summary { get; set; } = new();
        public List<KpiConfiguration> ActiveKpis { get; set; } = new();
        public List<ProductRankingEntry> TopFastMoving { get; set; } = new();
        public List<ProductRankingEntry> TopSlowMoving { get; set; } = new();
        public List<ProductRankingEntry> TopNonMoving { get; set; } = new();
        public List<ProductDTO> ClearanceRecommendations { get; set; } = new();
    }
}