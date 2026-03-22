using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IExecutiveDashboardService
    {
        Task<ExecutiveDashboardResponseDto> GetDashboardAsync(
            DateTime? startDate,
            DateTime? endDate,
            int topN = 5,
            string? movementCategory = null);
    }
}