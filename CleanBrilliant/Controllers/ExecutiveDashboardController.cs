using CleanBrilliant.Domain.DomainInterface;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/executive-dashboard")]
    public class ExecutiveDashboardController : ControllerBase
    {
        private readonly IExecutiveDashboardService _dashboardService;

        public ExecutiveDashboardController(IExecutiveDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet]
        public async Task<IActionResult> GetDashboard(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int topN = 5,
            [FromQuery] string? movementCategory = null)
        {
            var result = await _dashboardService.GetDashboardAsync(startDate, endDate, topN, movementCategory);
            return Ok(result);
        }
    }
}