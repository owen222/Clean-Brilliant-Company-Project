using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IForecastFactory
    {
        Forecast CreateForecast(
            int productId,
            int forecastPeriod,
            List<double>? predictedDemand,
            Forecast.Level confidenceLevel,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            string forecastMethod = "manual");
    }
}
