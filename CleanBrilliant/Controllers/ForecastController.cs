using Microsoft.AspNetCore.Mvc;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ForecastController : ControllerBase
    {
        private readonly IForecastMapper _forecastMapper;
        private readonly ReplenishmentForecastManager _forecastManager;
        private readonly IForecastFactory _forecastFactory;

        public ForecastController(
            IForecastMapper forecastMapper,
            ReplenishmentForecastManager forecastManager,
            IForecastFactory forecastFactory)
        {
            _forecastMapper = forecastMapper;
            _forecastManager = forecastManager;
            _forecastFactory = forecastFactory;
        }

        [HttpPost("predict")]
        public async Task<IActionResult> Predict([FromBody] PredictForecastRequest request)
        {
            if (request is null)
                return BadRequest(new { success = false, message = "Missing body." });

            if (request.ProductId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            if (request.ForecastPeriod <= 0)
                return BadRequest(new { success = false, message = "ForecastPeriod must be greater than 0." });

            if (!TryParseForecastMethod(request.ForecastMethod, out var method))
                return BadRequest(new { success = false, message = "ForecastMethod must be MOVING_AVERAGE, SEASONAL, or TREND_PROJECTION." });

            var forecast = await _forecastManager.CalculateDemandForecastAsync(
                request.ProductId,
                request.ForecastPeriod,
                method);

            return Ok(new
            {
                success = true,
                message = "Forecast prediction completed.",
                data = forecast
            });
        }

        /// <summary>
        /// Test endpoint to verify database connection
        /// GET: api/forecast/test-connection
        /// </summary>
        [HttpGet("test-connection")]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                var forecastCount = await _forecastMapper.CountAsync();

                return Ok(new
                {
                    success = true,
                    message = "Database connection successful",
                    forecastTableExists = true,
                    totalForecasts = forecastCount,
                    timestamp = DateTime.UtcNow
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

        /// <summary>
        /// Create a test forecast record
        /// POST: api/forecast/test-insert
        /// </summary>
        [HttpPost("test-insert")]
        public async Task<IActionResult> TestInsert([FromQuery] int productId = 1)
        {
            try
            {
                var testForecast = _forecastFactory.CreateForecast(
                    productId: productId,
                    forecastPeriod: 30,
                    predictedDemand: new List<double> { 10.5, 12.3, 11.8, 13.2, 14.1 },
                    recommendedOrderQuantity: 100,
                    suggestedReplenishmentDate: DateTime.UtcNow.AddDays(15),
                    currentStockLevel: 50,
                    leadTimeBuffer: 7,
                    forecastMethod: ForecastMethod.MOVING_AVERAGE
                );

                var forecastId = await _forecastMapper.InsertAsync(testForecast);

                return Ok(new
                {
                    success = true,
                    message = "Test forecast inserted successfully",
                    forecastId = forecastId,
                    productId = productId
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to insert test forecast",
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateForecastRequest request)
        {
            if (request is null)
                return BadRequest(new { success = false, message = "Missing body." });

            if (request.ProductId <= 0)
                return BadRequest(new { success = false, message = "Invalid productId." });

            if (request.ForecastPeriod <= 0)
                return BadRequest(new { success = false, message = "ForecastPeriod must be greater than 0." });

            if (request.RecommendedOrderQuantity < 0 || request.CurrentStockLevel < 0 || request.LeadTimeBuffer < 0)
                return BadRequest(new { success = false, message = "Quantity, stock level, and lead time buffer cannot be negative." });

            if (!TryParseForecastMethod(request.ForecastMethod, out var forecastMethod))
                return BadRequest(new { success = false, message = "ForecastMethod must be MOVING_AVERAGE, SEASONAL, or TREND_PROJECTION." });

            var forecast = _forecastFactory.CreateForecast(
                request.ProductId,
                request.ForecastPeriod,
                request.PredictedDemand ?? new List<double>(),
                request.RecommendedOrderQuantity,
                request.SuggestedReplenishmentDate,
                request.CurrentStockLevel,
                request.LeadTimeBuffer,
                forecastMethod
            );

            var forecastId = await _forecastMapper.InsertAsync(forecast);

            return Ok(new
            {
                success = true,
                forecastId,
                message = "Forecast created successfully"
            });
        }

        /// <summary>
        /// Get all forecasts
        /// GET: api/forecast
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var forecasts = await _forecastMapper.FindAllAsync();
                return Ok(new
                {
                    success = true,
                    count = forecasts.Count,
                    data = forecasts
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to retrieve forecasts",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Get forecast by product ID
        /// GET: api/forecast/product/{productId}
        /// </summary>
        [HttpGet("product/{productId}")]
        public async Task<IActionResult> GetByProduct(int productId)
        {
            try
            {
                var forecast = await _forecastMapper.FindByProductAsync(productId);
                
                if (forecast == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = $"No forecast found for product ID {productId}"
                    });
                }

                return Ok(new
                {
                    success = true,
                    data = forecast
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to retrieve forecast",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Delete all test forecasts (cleanup)
        /// DELETE: api/forecast/test-cleanup
        /// </summary>
        [HttpDelete("test-cleanup")]
        public async Task<IActionResult> TestCleanup()
        {
            try
            {
                var deletedCount = await _forecastMapper.DeleteAllAsync();

                return Ok(new
                {
                    success = true,
                    message = "Test cleanup completed",
                    deletedCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to cleanup test data",
                    error = ex.Message
                });
            }
        }

        public sealed class CreateForecastRequest
        {
            public int ProductId { get; set; }
            public int ForecastPeriod { get; set; }
            public List<double>? PredictedDemand { get; set; }
            public int RecommendedOrderQuantity { get; set; }
            public DateTime SuggestedReplenishmentDate { get; set; }
            public int CurrentStockLevel { get; set; }
            public string ForecastMethod { get; set; } = "MOVING_AVERAGE";
            public int LeadTimeBuffer { get; set; }
        }

        public sealed class PredictForecastRequest
        {
            public int ProductId { get; set; }
            public int ForecastPeriod { get; set; } = 30;
            public string ForecastMethod { get; set; } = "MOVING_AVERAGE";
        }

        private static bool TryParseForecastMethod(string? value, out ForecastMethod method)
        {
            if (Enum.TryParse(value, true, out method))
                return true;

            return ForecastMethodExtensions.TryParseStorageValue(value, out method);
        }
    }
}
