namespace CleanBrilliant.Domain.Entity
{
    public class TrendProjectionForecast : Forecast
    {
        private const double TrendWeight = 0.35;
        private const double BaselineWeight = 0.65;

        public TrendProjectionForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod = "trend_projection")
            : base(
                productId,
                forecastPeriod,
                predictedDemand,
                confidenceLevel,
                recommendedOrderQuantity,
                suggestedReplenishmentDate,
                currentStockLevel,
                leadTimeBuffer,
                forecastMethod)
        {
        }

        public override List<double> GeneratePredictedDemand(IReadOnlyList<int> historicalDemand, int forecastPeriod)
        {
            var period = Math.Max(forecastPeriod, 1);
            if (historicalDemand == null || historicalDemand.Count == 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var baseline = historicalDemand.Average();

            var halfWindow = Math.Max(historicalDemand.Count / 2, 1);
            var olderWindow = historicalDemand.Take(halfWindow).DefaultIfEmpty(0).Average();
            var newerWindow = historicalDemand.Skip(historicalDemand.Count - halfWindow).DefaultIfEmpty(0).Average();
            var trendPerDay = (newerWindow - olderWindow) / Math.Max(halfWindow, 1);

            var predicted = new List<double>(period);
            for (var day = 1; day <= period; day++)
            {
                var trendComponent = baseline + (trendPerDay * day);
                var blended = (BaselineWeight * baseline) + (TrendWeight * trendComponent);
                predicted.Add(Math.Max(blended, 0d));
            }

            return predicted;
        }
    }
}
