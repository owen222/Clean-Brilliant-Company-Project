using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.BoundaryInterface;

namespace CleanBrilliant.Domain.Control
{
    public class ReplenishmentForecastManager
    {
        // TODO: Implement TransactionGateway and StockGateway
        // private readonly ITransactionQuery _transactionQuery;
        // private readonly IStockQuery _stockQuery;
        private readonly ILeadTimeAnalyticsService _leadTimeAnalytics;
        private readonly IForecastMapper _forecastMapper;

        public ReplenishmentForecastManager(
            // ITransactionQuery transactionQuery,
            // IStockQuery stockQuery,
            ILeadTimeAnalyticsService leadTimeAnalytics,
            IForecastMapper forecastMapper)
        {
            // _transactionQuery = transactionQuery;
            // _stockQuery = stockQuery;
            _leadTimeAnalytics = leadTimeAnalytics;
            _forecastMapper = forecastMapper;
        }

        public async Task<Forecast> CalculateDemandForecastAsync(int productId, int forecastPeriod)
        {
            // Use last 3x forecastPeriod days of historical data for simple moving average
            var endDate = DateTime.UtcNow.Date;
            var startDate = endDate.AddDays(-3 * forecastPeriod);

            // TODO: Uncomment when TransactionGateway is implemented
            // var transactions = await _transactionQuery.GetTransactionsByProductAsync(productId, startDate, endDate);
            // // Aggregate outbound quantities by day (negative changes only)
            // var dailyOutbound = transactions
            //     .Where(t => t.QuantityChange < 0)
            //     .GroupBy(t => t.Date.Date)
            //     .ToDictionary(g => g.Key, g => Math.Abs(g.Sum(t => t.QuantityChange)));

            // // Fill missing days with 0
            // var allDays = Enumerable.Range(0, (endDate - startDate).Days + 1)
            //     .Select(offset => startDate.AddDays(offset))
            //     .ToDictionary(d => d, d => dailyOutbound.ContainsKey(d) ? dailyOutbound[d] : 0);

            // var historical = allDays.Values.ToList();
            
            // Temporary mock data until TransactionGateway is implemented
            var historical = new List<int> { 10, 12, 11, 13, 14, 10, 15, 12, 11, 13 };

            // Simple moving average forecast for next 'forecastPeriod' days
            var predictedDemand = new List<double>();
            for (int i = 0; i < forecastPeriod; i++)
            {
                // Use last 30 days average as prediction for each future day (simplistic)
                var recentAvg = historical.TakeLast(30).Average();
                predictedDemand.Add(recentAvg);
            }

            // Determine confidence level based on data variability (simplistic)
            var confidence = historical.Any() && historical.StdDev() < historical.Average() * 0.2
                ? Forecast.Level.high
                : Forecast.Level.medium;

            // TODO: Uncomment when StockGateway is implemented
            // var currentStock = await _stockQuery.GetCurrentStockLevelAsync(productId);
            var currentStock = 100; // Temporary mock value
            var avgLeadTime = await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, 90); // last 90 days
            var safetyStock = (int)(avgLeadTime * predictedDemand.Take(avgLeadTime).Average()); // simplistic
            var totalDemandDuringLeadTime = (int)(avgLeadTime * predictedDemand.Take(avgLeadTime).Average());
            var reorderQty = Math.Max(totalDemandDuringLeadTime - currentStock + safetyStock, 0);

            var suggestedDate = DateTime.UtcNow.AddDays(avgLeadTime); // simplistic

            var forecast = new Forecast(
                productId,
                forecastPeriod,
                predictedDemand,
                confidence,
                reorderQty,
                suggestedDate,
                currentStock,
                avgLeadTime // using lead time as buffer days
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
            // TODO: Uncomment when TransactionGateway is implemented
            // serviceLevel as percentage (e.g., 95)
            var avgLeadTime = await _leadTimeAnalytics.CalculateAverageLeadTimeAsync(productId, 90);
            // var transactions = await _transactionQuery.GetTransactionsByProductAsync(
            //     productId, DateTime.UtcNow.AddDays(-90), DateTime.UtcNow);
            // var outbound = transactions.Where(t => t.QuantityChange < 0).Select(t => Math.Abs(t.QuantityChange)).ToList();
            // if (!outbound.Any()) return 0;
            
            // Temporary mock data
            var outbound = new List<int> { 10, 12, 11, 13, 14, 10, 15, 12, 11, 13 };

            var avgDailyDemand = outbound.Average();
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