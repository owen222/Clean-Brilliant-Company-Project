using CleanBrilliant.Domain.Enums;

namespace CleanBrilliant.Domain.Entity
{
    public class KpiMetric
    {
        // Properties (Fields)
        public int KpiMetricId { get; set; } // Primary key
        public int CardId { get; set; } // Associated KPI card
        public KpiType KpiType { get; set; } // KPI Type (Enum)
        public float CurrentValue { get; set; } // Current value of the KPI
        public float PreviousValue { get; set; } // Previous value of the KPI
        public float ChangePercentage { get; set; } // Percentage change from previous to current value
        public TrendDirection TrendDirection { get; set; } // Trend direction (Enum)
        public float TargetValue { get; set; } // Target value for the KPI
        public KpiStatus KpiStatus { get; set; } // Status of the KPI (Enum)
        public DateTime LastUpdated { get; set; } // Last updated date and time

        // Constructor
        public KpiMetric(int kpiMetricId, int cardId, KpiType kpiType, float currentValue, float previousValue,
                         float changePercentage, TrendDirection trendDirection, float targetValue, KpiStatus kpiStatus, DateTime lastUpdated)
        {
            KpiMetricId = kpiMetricId;
            CardId = cardId;
            KpiType = kpiType;
            CurrentValue = currentValue;
            PreviousValue = previousValue;
            ChangePercentage = changePercentage;
            TrendDirection = trendDirection;
            TargetValue = targetValue;
            KpiStatus = kpiStatus;
            LastUpdated = lastUpdated;
        }

        // Example Method for displaying the KPI Metric details
        public string GetKpiMetricDetails()
        {
            return $"{KpiType}: {CurrentValue} (Change: {ChangePercentage}%, Status: {KpiStatus}) - Last Updated: {LastUpdated}";
        }
    }
}