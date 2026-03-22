using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/lead-time-analytics")]
    public sealed class LeadTimeAnalyticsController : ControllerBase
    {
        private readonly LeadTimeAnalyticsManager _analyticsManager;
        private readonly ILeadTimeSnapshotMapper _snapshotMapper;

        public LeadTimeAnalyticsController(
            LeadTimeAnalyticsManager analyticsManager,
            ILeadTimeSnapshotMapper snapshotMapper)
        {
            _analyticsManager = analyticsManager;
            _snapshotMapper = snapshotMapper;
        }

        [HttpGet("product/{productId:int}/average")]
        public async Task<IActionResult> GetAverageLeadTime([FromRoute] int productId, [FromQuery] int days = 30)
        {
            if (productId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            if (days <= 0)
                return BadRequest(new { success = false, message = "Days must be greater than 0." });

            var averageLeadTimeDays = await _analyticsManager.CalculateAverageLeadTimeAsync(productId, days);

            return Ok(new
            {
                success = true,
                productId,
                days,
                averageLeadTimeDays
            });
        }

        [HttpGet("product/{productId:int}/history")]
        public async Task<IActionResult> GetLeadTimeHistory([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            var snapshots = await _analyticsManager.GetLeadTimeHistoryAsync(productId);

            var payload = snapshots.Select(snapshot => new
            {
                snapshotId = snapshot.SnapshotId,
                productId = snapshot.ProductId,
                averageLeadTimeDays = snapshot.AverageLeadTimeDays,
                capturedAt = snapshot.CapturedAt
            });

            return Ok(new
            {
                success = true,
                count = snapshots.Count,
                data = payload
            });
        }

        [HttpGet("product/{productId:int}/std-dev")]
        public async Task<IActionResult> GetLeadTimeStdDev([FromRoute] int productId, [FromQuery] int days = 30)
        {
            if (productId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            if (days <= 0)
                return BadRequest(new { success = false, message = "Days must be greater than 0." });

            var stdDevDays = await _analyticsManager.CalculateLeadTimeStdDevAsync(productId, days);

            return Ok(new
            {
                success = true,
                productId,
                days,
                stdDevDays
            });
        }

        [HttpGet("product/{productId:int}/supplier-insight")]
        public async Task<IActionResult> GetSupplierInsight([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            var insight = await _analyticsManager.GetSupplierInsightAsync(productId);

            return Ok(new
            {
                success = true,
                data = insight
            });
        }

        [HttpPost("snapshot")]
        public async Task<IActionResult> CreateSnapshot([FromBody] CreateLeadTimeSnapshotRequest request)
        {
            if (request is null)
                return BadRequest(new { success = false, message = "Missing body." });

            if (request.ProductId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            if (request.AverageLeadTimeDays < 0)
                return BadRequest(new { success = false, message = "AverageLeadTimeDays cannot be negative." });

            var snapshot = new LeadTimeSnapshot(request.ProductId, request.AverageLeadTimeDays);
            var snapshotId = await _snapshotMapper.InsertAsync(snapshot);

            return Ok(new
            {
                success = true,
                snapshotId,
                productId = request.ProductId,
                averageLeadTimeDays = request.AverageLeadTimeDays
            });
        }

        [HttpGet("test-connection")]
        public async Task<IActionResult> TestConnection([FromQuery] int productId = 1)
        {
            try
            {
                var snapshots = await _snapshotMapper.FindByProductAsync(productId);

                return Ok(new
                {
                    success = true,
                    message = "Database connection successful",
                    productId,
                    snapshotCount = snapshots.Count,
                    table = "lead_time_snapshot"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Database connection failed",
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        public sealed class CreateLeadTimeSnapshotRequest
        {
            public int ProductId { get; set; }
            public int AverageLeadTimeDays { get; set; }
        }
    }
}