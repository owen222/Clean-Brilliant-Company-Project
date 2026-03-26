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

        public async Task<Forecast> CalculateDemandForecastAsync(int productId, int forecastPeriod, string forecastMethod = "moving_average")
        {
            if (forecastPeriod <= 0)
                forecastPeriod = 1;

            // Use last 3x forecastPeriod days of historical data for the selected heuristic forecast.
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

            var currentStock = await _stockQuery.GetProductCurrentStockLevel(productId);
            var avgLeadTime = await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, 90); // last 90 days
            var leadTimeWindow = Math.Max(avgLeadTime, 1);

            var forecast = _forecastFactory.CreateForecast(
                productId,
                forecastPeriod,
                new List<double>(),
                Forecast.Level.medium,
                0,
                DateTime.UtcNow,
                currentStock,
                avgLeadTime,
                forecastMethod
            );

            var predictedDemand = ResolvePredictedDemandByMethod(historical, forecastPeriod, forecastMethod, forecast);

            var demandDuringLeadTime = predictedDemand.Take(leadTimeWindow).DefaultIfEmpty(0).Average();
            var safetyStock = (int)(leadTimeWindow * demandDuringLeadTime); // simplistic
            var totalDemandDuringLeadTime = (int)(leadTimeWindow * demandDuringLeadTime);
            var reorderQty = Math.Max(totalDemandDuringLeadTime - currentStock + safetyStock, 0);

            var suggestedDate = DateTime.UtcNow.AddDays(leadTimeWindow); // simplistic

            // Confidence is kept as a persistence field for compatibility, but this implementation
            // does not derive a model-backed confidence score.
            forecast.SetPrediction(predictedDemand, Forecast.Level.medium);
            forecast.UpdateRecommendations(reorderQty, suggestedDate);

            // Save forecast
            await _forecastMapper.InsertAsync(forecast);

            return forecast;
        }

        private static List<double> ResolvePredictedDemandByMethod(
            IReadOnlyList<int> historical,
            int forecastPeriod,
            string forecastMethod,
            Forecast forecast)
        {
            var normalizedMethod = string.IsNullOrWhiteSpace(forecastMethod)
                ? "moving_average"
                : forecastMethod.Trim().ToLowerInvariant();

            return normalizedMethod switch
            {
                "seasonal_index" or "seasonal-index" or "seasonal" => GenerateSeasonalIndexPrediction(historical, forecastPeriod),
                "trend_projection" or "trend-projection" or "trend_based" or "trend-based" or "ml" or "machine_learning" or "machine-learning" => GenerateTrendProjectionPrediction(historical, forecastPeriod),
                "moving_average" or "moving-average" => GenerateMovingAveragePrediction(historical, forecastPeriod),
                _ => forecast.GeneratePredictedDemand(historical, forecastPeriod)
            };
        }

        private static List<double> GenerateMovingAveragePrediction(IReadOnlyList<int> historical, int forecastPeriod)
        {
            var period = Math.Max(forecastPeriod, 1);
            if (historical == null || historical.Count == 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var lookback = Math.Min(30, historical.Count);
            var movingAverage = historical.Skip(historical.Count - lookback).Average();
            return Enumerable.Repeat(movingAverage, period).ToList();
        }

        private static List<double> GenerateSeasonalIndexPrediction(IReadOnlyList<int> historical, int forecastPeriod)
        {
            var period = Math.Max(forecastPeriod, 1);
            if (historical == null || historical.Count == 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var seasonLength = Math.Min(7, historical.Count);
            var latestDemand = historical.Skip(Math.Max(0, historical.Count - seasonLength)).ToList();
            var overallAverage = historical.Average();
            if (overallAverage <= 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var indices = latestDemand.Select(value => value / overallAverage).ToList();
            var prediction = new List<double>(period);
            for (var i = 0; i < period; i++)
            {
                prediction.Add(overallAverage * indices[i % indices.Count]);
            }

            return prediction;
        }

        private static List<double> GenerateTrendProjectionPrediction(IReadOnlyList<int> historical, int forecastPeriod)
        {
            var period = Math.Max(forecastPeriod, 1);
            if (historical == null || historical.Count == 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var baseline = historical.Average();
            var halfWindow = Math.Max(historical.Count / 2, 1);
            var olderWindowAverage = historical.Take(halfWindow).DefaultIfEmpty(0).Average();
            var newerWindowAverage = historical.Skip(historical.Count - halfWindow).DefaultIfEmpty(0).Average();
            var dailyTrend = (newerWindowAverage - olderWindowAverage) / Math.Max(halfWindow, 1);

            const double baselineWeight = 0.65;
            const double trendWeight = 0.35;

            var prediction = new List<double>(period);
            for (var day = 1; day <= period; day++)
            {
                var trendComponent = baseline + (dailyTrend * day);
                var blended = (baselineWeight * baseline) + (trendWeight * trendComponent);
                prediction.Add(Math.Max(blended, 0d));
            }

            return prediction;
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
