using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Factory
{
    public class ForecastFactory : IForecastFactory
    {
        public Forecast CreateForecast(
            int productId,
            int forecastPeriod,
            List<double>? predictedDemand,
            Forecast.Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod = "manual")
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

            var normalizedForecastMethod = string.IsNullOrWhiteSpace(forecastMethod)
                ? "manual"
                : forecastMethod.Trim();

            return CreateConcreteForecast(
                productId,
                forecastPeriod,
                safePredictedDemand,
                confidenceLevel,
                recommendedOrderQuantity,
                suggestedReplenishmentDate,
                currentStockLevel,
                leadTimeBuffer,
                normalizedForecastMethod);
        }

        private static Forecast CreateConcreteForecast(
            int productId,
            int forecastPeriod,
            List<double> predictedDemand,
            Forecast.Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod)
        {
            var method = forecastMethod.Trim().ToLowerInvariant();

            return method switch
            {
                "seasonal_index" or "seasonal-index" or "seasonal" => new SeasonalForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    confidenceLevel,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod),
                "trend_projection" or "trend-projection" or "trend_based" or "trend-based" or "ml" or "machine_learning" or "machine-learning" => new TrendProjectionForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    confidenceLevel,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod),
                _ => new MovingAverageForecast(
                    productId,
                    forecastPeriod,
                    predictedDemand,
                    confidenceLevel,
                    recommendedOrderQuantity,
                    suggestedReplenishmentDate,
                    currentStockLevel,
                    leadTimeBuffer,
                    forecastMethod)
            };
        }
    }
}
