using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/inventory-movement-analysis")]
    public sealed class InventoryMovementAnalysisController : ControllerBase
    {
        private readonly IInventoryMovementAnalysisService _analysisService;

        public InventoryMovementAnalysisController(IInventoryMovementAnalysisService analysisService)
        {
            _analysisService = analysisService;
        }

        [HttpPost("snapshots/generate")]
        public async Task<IActionResult> GenerateSnapshots([FromBody] GenerateSnapshotsRequest? request)
        {
            if (!TryCreateDateRange(request?.StartDate, request?.EndDate, out var dateRange, out var error))
                return BadRequest(new { success = false, message = error });

            var batch = await _analysisService.GenerateSnapshots(dateRange);
            if (!batch.Generated && batch.Snapshots.Count == 0)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    success = false,
                    message = "Unable to generate or load inventory movement snapshots right now.",
                    periodStart = batch.Range.StartDate,
                    periodEnd = batch.Range.EndDate
                });
            }

            return Ok(new
            {
                success = true,
                generated = batch.Generated,
                periodStart = batch.Range.StartDate,
                periodEnd = batch.Range.EndDate,
                count = batch.Snapshots.Count,
                data = batch.Snapshots.Select(MapSnapshot)
            });
        }

        [HttpGet("snapshots")]
        public async Task<IActionResult> GetSnapshots([FromQuery] DateOnly? startDate, [FromQuery] DateOnly? endDate)
        {
            if (!TryCreateDateRange(startDate, endDate, out var dateRange, out var error))
                return BadRequest(new { success = false, message = error });

            var batch = await _analysisService.GetSnapshots(dateRange);
            return Ok(new
            {
                success = true,
                periodStart = batch.Range.StartDate,
                periodEnd = batch.Range.EndDate,
                count = batch.Snapshots.Count,
                data = batch.Snapshots.Select(MapSnapshot)
            });
        }

        [HttpGet("top-fast")]
        public Task<IActionResult> GetTopFastMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.FAST, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("top-slow")]
        public Task<IActionResult> GetTopSlowMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.SLOW, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("top-non-moving")]
        public Task<IActionResult> GetTopNonMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.NON_MOVING, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("clearance-recommendations")]
        public async Task<IActionResult> GetClearanceRecommendations([FromQuery] DateOnly? asOf = null, [FromQuery] int limit = 10)
        {
            if (limit <= 0)
                return BadRequest(new { success = false, message = "Limit must be greater than 0." });

            var result = await _analysisService.GetClearanceRecommendations(asOf, limit);
            return Ok(new
            {
                success = true,
                asOf = result.AsOf,
                count = result.Recommendations.Count,
                data = result.Recommendations.Select(entry => new
                {
                    productId = entry.Product.GetProductId(),
                    name = entry.Product.GetName(),
                    description = entry.Product.GetDescription(),
                    movementCategory = entry.MovementCategory.ToString(),
                    daysSinceLastOutbound = entry.DaysSinceLastOutbound,
                    unitCost = entry.Product.GetUnitCost(),
                    sellPrice = entry.Product.GetSellPrice()
                })
            });
        }

        private async Task<IActionResult> GetRankings(
            MovementCategory category,
            DateOnly? startDate,
            DateOnly? endDate,
            int n,
            decimal minVelocity,
            decimal? maxVelocity)
        {
            if (!TryCreateDateRange(startDate, endDate, out var dateRange, out var error))
                return BadRequest(new { success = false, message = error });

            if (n <= 0)
                return BadRequest(new { success = false, message = "n must be greater than 0." });

            if (minVelocity < 0)
                return BadRequest(new { success = false, message = "MinVelocity cannot be negative." });

            if (maxVelocity.HasValue && maxVelocity.Value < minVelocity)
                return BadRequest(new { success = false, message = "MaxVelocity cannot be less than MinVelocity." });

            var result = category switch
            {
                MovementCategory.FAST => await _analysisService.GetTopFastMoving(dateRange, minVelocity, maxVelocity, n),
                MovementCategory.SLOW => await _analysisService.GetTopSlowMoving(dateRange, minVelocity, maxVelocity, n),
                _ => await _analysisService.GetTopNonMoving(dateRange, minVelocity, maxVelocity, n)
            };

            return Ok(new
            {
                success = true,
                periodStart = result.Range.StartDate,
                periodEnd = result.Range.EndDate,
                count = result.Rankings.Count,
                data = result.Rankings.Select(entry => new
                {
                    rank = entry.Rank,
                    productId = entry.ProductId,
                    productName = entry.ProductName,
                    totalOutboundQty = entry.TotalOutboundQty,
                    avgOutboundPerDay = entry.SalesVelocity,
                    salesVelocity = entry.SalesVelocity,
                    lastOutboundDate = entry.LastOutboundDate,
                    movementCategory = entry.MovementCategory,
                    daysSinceLastOutbound = entry.DaysSinceLastOutbound,
                    currentStock = entry.CurrentStock
                })
            });
        }

        private static bool TryCreateDateRange(
            DateOnly? startDate,
            DateOnly? endDate,
            out DateRange? dateRange,
            out string? error)
        {
            if (startDate is null ^ endDate is null)
            {
                dateRange = null;
                error = "StartDate and EndDate must be provided together.";
                return false;
            }

            if (startDate.HasValue && endDate.HasValue)
            {
                if (endDate.Value < startDate.Value)
                {
                    dateRange = null;
                    error = "EndDate cannot be before StartDate.";
                    return false;
                }

                dateRange = new DateRange(startDate.Value, endDate.Value);
                error = null;
                return true;
            }

            dateRange = null;
            error = null;
            return true;
        }

        private static object MapSnapshot(InventoryMovementSnapshot snapshot)
        {
            return new
            {
                inventorySnapshotId = snapshot.InventorySnapshotId,
                productId = snapshot.ProductId,
                periodStart = snapshot.PeriodStart,
                periodEnd = snapshot.PeriodEnd,
                totalOutboundQty = snapshot.TotalOutboundQty,
                avgOutboundPerDay = snapshot.SalesVelocity,
                salesVelocity = snapshot.SalesVelocity,
                daysInStock = snapshot.DaysInStock,
                daysSinceLastOutbound = snapshot.DaysSinceLastOutbound,
                lastOutboundDate = snapshot.LastOutboundDate,
                currentStock = snapshot.CurrentStock,
                movementCategory = snapshot.MovementCategory.ToString(),
                generatedAt = snapshot.GeneratedAt
            };
        }

        public sealed class GenerateSnapshotsRequest
        {
            public DateOnly? StartDate { get; init; }
            public DateOnly? EndDate { get; init; }
        }
    }
}
