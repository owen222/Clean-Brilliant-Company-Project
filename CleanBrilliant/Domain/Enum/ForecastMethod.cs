namespace CleanBrilliant.Domain.Enum
{
    public enum ForecastMethod
    {
        MOVING_AVERAGE,
        SEASONAL,
        TREND_PROJECTION
    }

    public static class ForecastMethodExtensions
    {
        public static string ToStorageValue(this ForecastMethod method) =>
            method switch
            {
                ForecastMethod.MOVING_AVERAGE => "moving_average",
                ForecastMethod.SEASONAL => "seasonal_index",
                ForecastMethod.TREND_PROJECTION => "trend_projection",
                _ => "moving_average"
            };

        public static bool TryParseStorageValue(string? value, out ForecastMethod method)
        {
            var normalized = string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToLowerInvariant();

            method = normalized switch
            {
                "moving_average" or "moving-average" => ForecastMethod.MOVING_AVERAGE,
                "seasonal_index" or "seasonal-index" or "seasonal" => ForecastMethod.SEASONAL,
                "trend_projection" or "trend-projection" or "trend_based" or "trend-based" or "ml" or "machine_learning" or "machine-learning" => ForecastMethod.TREND_PROJECTION,
                _ => ForecastMethod.MOVING_AVERAGE
            };

            return normalized is
                "moving_average" or "moving-average" or
                "seasonal_index" or "seasonal-index" or "seasonal" or
                "trend_projection" or "trend-projection" or "trend_based" or "trend-based" or "ml" or "machine_learning" or "machine-learning";
        }
    }
}
