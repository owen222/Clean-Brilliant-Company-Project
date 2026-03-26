using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Infrastructure;
using Npgsql;
using NpgsqlTypes;
using System.Reflection;
using System.Text.Json;

namespace CleanBrilliant.Data.Mappers
{
    public class ForecastMapper : IForecastMapper
    {
        private static readonly PropertyInfo ForecastIdProperty = typeof(Forecast)
            .GetProperty(nameof(Forecast.ForecastId), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not access ForecastId property.");

        private static readonly PropertyInfo LastUpdatedProperty = typeof(Forecast)
            .GetProperty(nameof(Forecast.LastUpdated), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Could not access LastUpdated property.");

        private readonly string _connString;

        public ForecastMapper(IConfiguration config)
        {
            _connString = DbConnectionStringFactory.Create(config);
        }

        public async Task<List<Forecast>> FindAllAsync()
        {
            const string sql = @"
              SELECT forecast_id, product_id, forecast_period, predicted_demand,
                       confidence_level, recommended_order_quantity, suggested_replenishment_date,
                  current_stock_level, forecast_method, lead_time_buffer, last_updated
                FROM forecast
                ORDER BY forecast_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var forecasts = new List<Forecast>();

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                forecasts.Add(MapForecast(reader));
            }

            return forecasts;
        }

        public async Task<int> CountAsync()
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM forecast;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var result = await cmd.ExecuteScalarAsync();
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<Forecast?> FindByProductAsync(int productId)
        {
            const string sql = @"
                SELECT forecast_id, product_id, forecast_period, predicted_demand,
                       confidence_level, recommended_order_quantity, suggested_replenishment_date,
                       current_stock_level, forecast_method, lead_time_buffer, last_updated
                FROM forecast
                WHERE product_id = @productId
                ORDER BY last_updated DESC
                LIMIT 1;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", productId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
            {
                return null;
            }

            return MapForecast(reader);
        }

        public async Task<List<Forecast>> FindExpiringForecastsAsync(DateTime before)
        {
            const string sql = @"
                SELECT forecast_id, product_id, forecast_period, predicted_demand,
                       confidence_level, recommended_order_quantity, suggested_replenishment_date,
                       current_stock_level, forecast_method, lead_time_buffer, last_updated
                FROM forecast
                WHERE suggested_replenishment_date < @before
                ORDER BY suggested_replenishment_date ASC;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("before", before);

            var forecasts = new List<Forecast>();
            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                forecasts.Add(MapForecast(reader));
            }

            return forecasts;
        }

        public async Task<int> InsertAsync(Forecast forecast)
        {
            const string sql = @"
                INSERT INTO forecast (
                    product_id,
                    forecast_period,
                    predicted_demand,
                    confidence_level,
                    recommended_order_quantity,
                    suggested_replenishment_date,
                    current_stock_level,
                    forecast_method,
                    lead_time_buffer,
                    last_updated
                )
                VALUES (
                    @productId,
                    @forecastPeriod,
                    @predictedDemand,
                    @confidenceLevel::confidence_level,
                    @recommendedOrderQuantity,
                    @suggestedReplenishmentDate,
                    @currentStockLevel,
                    @forecastMethod,
                    @leadTimeBuffer,
                    @lastUpdated
                )
                RETURNING forecast_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", forecast.ProductId);
            cmd.Parameters.AddWithValue("forecastPeriod", forecast.ForecastPeriod);
            cmd.Parameters.Add("predictedDemand", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(forecast.PredictedDemand);
            cmd.Parameters.AddWithValue("confidenceLevel", forecast.ConfidenceLevel.ToString().ToUpperInvariant());
            cmd.Parameters.AddWithValue("recommendedOrderQuantity", forecast.RecommendedOrderQuantity);
            cmd.Parameters.AddWithValue("suggestedReplenishmentDate", forecast.SuggestedReplenishmentDate);
            cmd.Parameters.AddWithValue("currentStockLevel", forecast.CurrentStockLevel);
            cmd.Parameters.AddWithValue("forecastMethod", forecast.ForecastMethod);
            cmd.Parameters.AddWithValue("leadTimeBuffer", forecast.LeadTimeBuffer);
            cmd.Parameters.AddWithValue("lastUpdated", forecast.LastUpdated);

            var result = await cmd.ExecuteScalarAsync();
            var forecastId = result == null ? 0 : Convert.ToInt32(result);
            ForecastIdProperty.SetValue(forecast, forecastId);
            return forecastId;
        }

        public async Task UpdateAsync(Forecast forecast)
        {
            const string sql = @"
                UPDATE forecast
                SET product_id = @productId,
                    forecast_period = @forecastPeriod,
                    predicted_demand = @predictedDemand,
                    confidence_level = @confidenceLevel::confidence_level,
                    recommended_order_quantity = @recommendedOrderQuantity,
                    suggested_replenishment_date = @suggestedReplenishmentDate,
                    current_stock_level = @currentStockLevel,
                    forecast_method = @forecastMethod,
                    lead_time_buffer = @leadTimeBuffer,
                    last_updated = @lastUpdated
                WHERE forecast_id = @forecastId;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", forecast.ProductId);
            cmd.Parameters.AddWithValue("forecastPeriod", forecast.ForecastPeriod);
            cmd.Parameters.Add("predictedDemand", NpgsqlDbType.Jsonb).Value = JsonSerializer.Serialize(forecast.PredictedDemand);
            cmd.Parameters.AddWithValue("confidenceLevel", forecast.ConfidenceLevel.ToString().ToUpperInvariant());
            cmd.Parameters.AddWithValue("recommendedOrderQuantity", forecast.RecommendedOrderQuantity);
            cmd.Parameters.AddWithValue("suggestedReplenishmentDate", forecast.SuggestedReplenishmentDate);
            cmd.Parameters.AddWithValue("currentStockLevel", forecast.CurrentStockLevel);
            cmd.Parameters.AddWithValue("forecastMethod", forecast.ForecastMethod);
            cmd.Parameters.AddWithValue("leadTimeBuffer", forecast.LeadTimeBuffer);
            cmd.Parameters.AddWithValue("lastUpdated", forecast.LastUpdated);
            cmd.Parameters.AddWithValue("forecastId", forecast.ForecastId);

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> ArchiveOldForecastsAsync(DateTime before)
        {
            const string sql = @"
                DELETE FROM forecast
                WHERE last_updated < @before;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("before", before);

            return await cmd.ExecuteNonQueryAsync();
        }

        public async Task<int> DeleteAllAsync()
        {
            const string sql = @"
                DELETE FROM forecast;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            return await cmd.ExecuteNonQueryAsync();
        }

        private static Forecast MapForecast(NpgsqlDataReader reader)
        {
            var productId = reader.GetInt32(reader.GetOrdinal("product_id"));
            var forecastPeriod = reader.GetInt32(reader.GetOrdinal("forecast_period"));
            var predictedDemand = ReadPredictedDemand(reader, "predicted_demand");
            var confidenceLevel = ReadConfidenceLevel(reader, "confidence_level");
            var recommendedOrderQuantity = reader.GetInt32(reader.GetOrdinal("recommended_order_quantity"));
            var suggestedReplenishmentDate = reader.GetDateTime(reader.GetOrdinal("suggested_replenishment_date"));
            var currentStockLevel = reader.GetInt32(reader.GetOrdinal("current_stock_level"));
            var forecastMethod = ReadOptionalString(reader, "forecast_method");
            var leadTimeBuffer = reader.GetInt32(reader.GetOrdinal("lead_time_buffer"));
            var forecastId = reader.GetInt32(reader.GetOrdinal("forecast_id"));
            var lastUpdated = reader.GetDateTime(reader.GetOrdinal("last_updated"));

            var forecast = CreateForecastByMethod(
                productId,
                forecastPeriod,
                predictedDemand,
                confidenceLevel,
                recommendedOrderQuantity,
                suggestedReplenishmentDate,
                currentStockLevel,
                leadTimeBuffer,
                forecastMethod);

            ForecastIdProperty.SetValue(forecast, forecastId);
            LastUpdatedProperty.SetValue(forecast, lastUpdated);

            return forecast;
        }

        private static Forecast CreateForecastByMethod(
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
            var method = string.IsNullOrWhiteSpace(forecastMethod)
                ? "moving_average"
                : forecastMethod.Trim().ToLowerInvariant();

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

        private static List<double> ReadPredictedDemand(NpgsqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
            {
                return new List<double>();
            }

            var raw = reader.GetValue(ordinal);
            return raw switch
            {
                double[] values => values.ToList(),
                float[] values => values.Select(Convert.ToDouble).ToList(),
                decimal[] values => values.Select(Convert.ToDouble).ToList(),
                IEnumerable<double> values => values.ToList(),
                string json => ParsePredictedDemandJson(json),
                _ => new List<double>()
            };
        }

        private static List<double> ParsePredictedDemandJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<double>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<double>>(json) ?? new List<double>();
            }
            catch
            {
                return new List<double>();
            }
        }

        private static Forecast.Level ReadConfidenceLevel(NpgsqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
            {
                return Forecast.Level.medium;
            }

            var raw = reader.GetValue(ordinal);
            if (raw is int intValue)
            {
                return Enum.IsDefined(typeof(Forecast.Level), intValue)
                    ? (Forecast.Level)intValue
                    : Forecast.Level.medium;
            }

            if (raw is short shortValue)
            {
                var intFromShort = Convert.ToInt32(shortValue);
                return Enum.IsDefined(typeof(Forecast.Level), intFromShort)
                    ? (Forecast.Level)intFromShort
                    : Forecast.Level.medium;
            }

            if (raw is string text && Enum.TryParse<Forecast.Level>(text, true, out var parsed))
            {
                return parsed;
            }

            return Forecast.Level.medium;
        }

        private static string ReadOptionalString(NpgsqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? string.Empty : reader.GetString(ordinal);
        }
    }
}
