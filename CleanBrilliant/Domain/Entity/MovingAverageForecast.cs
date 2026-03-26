using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.Entity
{
    public class MovingAverageForecast : Forecast
    {
        private const int DefaultWindowSize = 30;

        public MovingAverageForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            ForecastMethod forecastMethod = ForecastMethod.MOVING_AVERAGE)
            : base(
                productId,
                forecastPeriod,
                predictedDemand,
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
