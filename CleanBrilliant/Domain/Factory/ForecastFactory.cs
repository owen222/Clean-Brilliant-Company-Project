using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.Factory
{
    public class ForecastFactory : IForecastFactory
    {
        public Forecast CreateForecast(
            int productId,
            int forecastPeriod,
            List<double>? predictedDemand,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            ForecastMethod forecastMethod = ForecastMethod.MOVING_AVERAGE)
        {
            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than 0.", nameof(productId));

            if (forecastPeriod <= 0)
                throw new ArgumentException("ForecastPeriod must be greater than 0.", nameof(forecastPeriod));

            if (recommendedOrderQuantity < 0)
                throw new ArgumentException("RecommendedOrderQuantity cannot be negative.", nameof(recommendedOrderQuantity));

            if (currentStockLevel < 0)
                throw new ArgumentException("CurrentStockLevel cannot be negative.", nameof(currentStockLevel));

            if (leadTimeBuffer < 0)
                throw new ArgumentException("LeadTimeBuffer cannot be negative.", nameof(leadTimeBuffer));

            var safePredictedDemand = predictedDemand ?? new List<double>();
            if (safePredictedDemand.Any(v => v < 0))
                throw new ArgumentException("PredictedDemand values cannot be negative.", nameof(predictedDemand));

            return CreateConcreteForecast(
                productId,
                forecastPeriod,
                safePredictedDemand,
                recommendedOrderQuantity,
                suggestedReplenishmentDate,
                currentStockLevel,
                leadTimeBuffer,
                forecastMethod);
        }

        private static Forecast CreateConcreteForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            ForecastMethod forecastMethod)
        {
            return forecastMethod switch
            {
                ForecastMethod.SEASONAL => new SeasonalForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod),
                ForecastMethod.TREND_PROJECTION => new TrendProjectionForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod),
                _ => new MovingAverageForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod)
            };
        }
    }
}
