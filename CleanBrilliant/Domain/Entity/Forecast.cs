namespace CleanBrilliant.Domain.Entity
{
    public class Forecast
    {
        public enum Level { low, medium, high }
        public int ForecastId { get; private set; }
        public int ProductId { get; private set; }
        public int ForecastPeriod { get; private set; }          // days
        public List<double> PredictedDemand { get; private set; } // daily demand forecast
        public Level ConfidenceLevel { get; private set; }
        public int RecommendedOrderQuantity { get; private set; }
        public DateTime SuggestedReplenishmentDate { get; private set; }
        public int CurrentStockLevel { get; private set; }
        public string ForecastMethod { get; private set; }
        public int LeadTimeBuffer { get; private set; }           // buffer in days
        public DateTime LastUpdated { get; private set; }

        // EF Core constructor
        private Forecast() 
        { 
            PredictedDemand = new List<double>();
            ForecastMethod = string.Empty;
        }

        public Forecast(int productId, int forecastPeriod, List<double> predictedDemand,
                        Level confidenceLevel, int recommendedOrderQuantity,
                        DateTime suggestedReplenishmentDate, int currentStockLevel,
                        int leadTimeBuffer, string forecastMethod = "manual")
        {
            ProductId = productId;
            ForecastPeriod = forecastPeriod;
            PredictedDemand = predictedDemand;
            ConfidenceLevel = confidenceLevel;
            RecommendedOrderQuantity = recommendedOrderQuantity;
            SuggestedReplenishmentDate = suggestedReplenishmentDate;
            CurrentStockLevel = currentStockLevel;
            ForecastMethod = forecastMethod;
            LeadTimeBuffer = leadTimeBuffer;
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