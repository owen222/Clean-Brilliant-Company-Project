namespace CleanBrilliant.Domain.Entity
{
    public class SeasonalForecast : Forecast
    {
        private const int DefaultSeasonLength = 7;

        public SeasonalForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod = "seasonal_index")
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

            var seasonLength = Math.Min(DefaultSeasonLength, historicalDemand.Count);
            var latestDemand = historicalDemand.Skip(Math.Max(0, historicalDemand.Count - seasonLength)).ToList();
            var overallAverage = historicalDemand.Average();
            if (overallAverage <= 0)
            {
                return Enumerable.Repeat(0d, period).ToList();
            }

            var seasonalIndices = latestDemand
                .Select(value => value / overallAverage)
                .ToList();

            var result = new List<double>(period);
            for (var i = 0; i < period; i++)
            {
                var index = seasonalIndices[i % seasonalIndices.Count];
                result.Add(overallAverage * index);
            }

            return result;
        }
    }
}
