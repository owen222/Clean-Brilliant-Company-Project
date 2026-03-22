using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.BoundaryInterface;
using System.Linq;

namespace CleanBrilliant.Domain.Control
{
    public class ReplenishmentForecastManager
    {
        private readonly ITransactionDataGateway _transactionDataGateway;
        private readonly IStockQuery _stockQuery;
        private readonly ILeadTimeAnalyticsService _leadTimeAnalytics;
        private readonly IForecastMapper _forecastMapper;
        private readonly IForecastFactory _forecastFactory;

        public ReplenishmentForecastManager(
            ITransactionDataGateway transactionDataGateway,
            IStockQuery stockQuery,
            ILeadTimeAnalyticsService leadTimeAnalytics,
            IForecastMapper forecastMapper,
            IForecastFactory forecastFactory)
        {
            _transactionDataGateway = transactionDataGateway;
            _stockQuery = stockQuery;
            _leadTimeAnalytics = leadTimeAnalytics;
            _forecastMapper = forecastMapper;
            _forecastFactory = forecastFactory;
        }

        public async Task<Forecast> CalculateDemandForecastAsync(int productId, int forecastPeriod)
        {
            if (forecastPeriod <= 0)
                forecastPeriod = 1;

            // Use last 3x forecastPeriod days of historical data for simple moving average
            var endDate = DateTime.UtcNow.Date;
            var startDate = endDate.AddDays(-3 * forecastPeriod);

            var transactions = await _transactionDataGateway.FindByProductAndDate(productId, startDate, endDate);
            // Aggregate outbound quantities by day (negative changes only)
            var dailyOutbound = transactions
                .Where(t => t.GetQuantityChange() < 0)
                .GroupBy(t => t.GetTimeStamp().Date)
                .ToDictionary(g => g.Key, g => Math.Abs(g.Sum(t => t.GetQuantityChange())));

            // Fill missing days with 0
            var allDays = Enumerable.Range(0, (endDate - startDate).Days + 1)
                .Select(offset => startDate.AddDays(offset))
                .ToDictionary(d => d, d => dailyOutbound.ContainsKey(d) ? dailyOutbound[d] : 0);

            var historical = allDays.Values.ToList();
            if (!historical.Any())
                historical = new List<int> { 0 };

            // Simple moving average forecast for next 'forecastPeriod' days
            var predictedDemand = new List<double>();
            for (int i = 0; i < forecastPeriod; i++)
            {
                // Use last 30 days average as prediction for each future day (simplistic)
                var recentAvg = historical.TakeLast(Math.Min(30, historical.Count)).Average();
                predictedDemand.Add(recentAvg);
            }

            // Determine confidence level based on data variability (simplistic)
            var historicalAverage = historical.Average();
            var confidence = historicalAverage > 0 && historical.StdDev() < historicalAverage * 0.2
                ? Forecast.Level.high
                : Forecast.Level.medium;

            var currentStock = await _stockQuery.GetProductCurrentStockLevel(productId);
            var avgLeadTime = await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, 90); // last 90 days
            var leadTimeWindow = Math.Max(avgLeadTime, 1);
            var demandDuringLeadTime = predictedDemand.Take(leadTimeWindow).DefaultIfEmpty(0).Average();
            var safetyStock = (int)(avgLeadTime * demandDuringLeadTime); // simplistic
            var totalDemandDuringLeadTime = (int)(avgLeadTime * demandDuringLeadTime);
            var reorderQty = Math.Max(totalDemandDuringLeadTime - currentStock + safetyStock, 0);

            var suggestedDate = DateTime.UtcNow.AddDays(avgLeadTime); // simplistic

            var forecast = _forecastFactory.CreateForecast(
                productId,
                forecastPeriod,
                predictedDemand,
                confidence,
                reorderQty,
                suggestedDate,
                currentStock,
                avgLeadTime,
                "moving_average"
            );

            // Save forecast
            await _forecastMapper.InsertAsync(forecast);

            return forecast;
        }

        public async Task<DateTime> CalculateNextReplenishmentDateAsync(int productId)
        {
            var forecast = await _forecastMapper.FindByProductAsync(productId);
            if (forecast == null)
                return DateTime.UtcNow; // fallback

            return forecast.SuggestedReplenishmentDate;
        }

        public async Task<int> CalculateSafetyStockAsync(int productId, int serviceLevel)
        {
            // serviceLevel as percentage (e.g., 95)
            var avgLeadTime = await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, 90);
            var transactions = await _transactionDataGateway.FindByProductAndDate(
                productId, DateTime.UtcNow.AddDays(-90), DateTime.UtcNow);
            var outbound = transactions
                .Where(t => t.GetQuantityChange() < 0)
                .Select(t => Math.Abs(t.GetQuantityChange()))
                .ToList();
            if (!outbound.Any()) return 0;

            var demandStdDev = outbound.StdDev();
            // Z-score for service level (simplified)
            double z = serviceLevel switch
            {
                >= 99 => 2.33,
                >= 95 => 1.65,
                >= 90 => 1.28,
                _ => 1.0
            };
            var safetyStock = (int)(z * Math.Sqrt(avgLeadTime) * demandStdDev);
            return safetyStock;
        }

        public async Task<int> CalculateAverageLeadTimeAsync(int productId, int days)
        {
            // Delegates to analytics service
            return await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, days);
        }
    }

    // Helper extension for standard deviation
    internal static class Extensions
    {
        public static double StdDev(this IEnumerable<int> values)
        {
            var list = values.ToList();
            if (list.Count <= 1) return 0;
            var avg = list.Average();
            var sumSquares = list.Sum(v => Math.Pow(v - avg, 2));
            return Math.Sqrt(sumSquares / (list.Count - 1));
        }
    }
}