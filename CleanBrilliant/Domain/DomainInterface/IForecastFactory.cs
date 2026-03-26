using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IForecastFactory
    {
        Forecast CreateForecast(
            int productId,
            int forecastPeriod,
            List<double>? predictedDemand,
            int recommendedOrderQuantity,
            DateTime suggestedReplenishmentDate,
            int currentStockLevel,
            int leadTimeBuffer,
            ForecastMethod forecastMethod = ForecastMethod.MOVING_AVERAGE);
    }
}
