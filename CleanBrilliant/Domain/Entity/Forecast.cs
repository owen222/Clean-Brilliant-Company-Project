using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.Entity
{
    public abstract class Forecast
    {
        public int ForecastId { get; private set; }
        public int ProductId { get; private set; }
        public int ForecastPeriod { get; private set; }          // days
        public List<double> PredictedDemand { get; private set; } // daily demand forecast
        public int RecommendedOrderQuantity { get; private set; }
        public DateTime SuggestedReplenishmentDate { get; private set; }
        public int CurrentStockLevel { get; private set; }
        public ForecastMethod ForecastMethod { get; private set; }
        public int LeadTimeBuffer { get; private set; }           // buffer in days
        public DateTime LastUpdated { get; private set; }

        // EF Core constructor
        private Forecast() 
        { 
            PredictedDemand = new List<double>();
            ForecastMethod = ForecastMethod.MOVING_AVERAGE;
        }

        protected Forecast(int productId, int forecastPeriod, List<double> predictedDemand,
                           int recommendedOrderQuantity,
                           DateTime suggestedReplenishmentDate, int currentStockLevel,
                           int leadTimeBuffer, ForecastMethod forecastMethod = ForecastMethod.MOVING_AVERAGE)
        {
            ProductId = productId;
            ForecastPeriod = forecastPeriod;
            PredictedDemand = predictedDemand;
            RecommendedOrderQuantity = recommendedOrderQuantity;
            SuggestedReplenishmentDate = suggestedReplenishmentDate;
            CurrentStockLevel = currentStockLevel;
            ForecastMethod = forecastMethod;
            LeadTimeBuffer = leadTimeBuffer;
            LastUpdated = DateTime.UtcNow;
        }

        public abstract List<double> GeneratePredictedDemand(IReadOnlyList<int> historicalDemand, int forecastPeriod);

        public void SetPrediction(List<double> predictedDemand)
        {
            PredictedDemand = predictedDemand ?? new List<double>();
            LastUpdated = DateTime.UtcNow;
        }

        public void UpdateRecommendations(int recommendedOrderQuantity, DateTime suggestedReplenishmentDate)
        {
            RecommendedOrderQuantity = recommendedOrderQuantity;
            SuggestedReplenishmentDate = suggestedReplenishmentDate;
            LastUpdated = DateTime.UtcNow;
        }
    }
}
