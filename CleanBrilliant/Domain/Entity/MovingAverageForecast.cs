namespace CleanBrilliant.Domain.Entity
{
    public class MovingAverageForecast : Forecast
    {
        private const int DefaultWindowSize = 30;

        public MovingAverageForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod = "moving_average")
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

            var lookback = Math.Min(DefaultWindowSize, historicalDemand.Count);
            var recentAverage = historicalDemand.Skip(historicalDemand.Count - lookback).Average();

            return Enumerable.Repeat(recentAverage, period).ToList();
        }
    }
}
