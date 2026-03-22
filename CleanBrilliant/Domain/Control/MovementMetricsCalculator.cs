using CleanBrilliant.Domain.DomainInterface;
using Npgsql;
using NpgsqlTypes;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementMetricsCalculator : IInventoryMovementMetrics
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(8);

        private readonly NpgsqlDataSource _dataSource;

        public MovementMetricsCalculator(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<decimal> ComputeSalesVelocity(int productId, DateOnly start, DateOnly end)
        {
            ValidateProductId(productId);
            ValidateDateRange(start, end);

            using var cts = new CancellationTokenSource(OperationTimeout);
            var totalOutboundQty = await GetTotalOutboundQty(productId, start, end, cts.Token);
            var inclusiveDayCount = end.DayNumber - start.DayNumber + 1;

            return inclusiveDayCount <= 0
                ? 0m
                : decimal.Divide(totalOutboundQty, inclusiveDayCount);
        }

        public async Task<int> ComputeDaysInStock(int productId, DateOnly asOf)
        {
            ValidateProductId(productId);

            using var cts = new CancellationTokenSource(OperationTimeout);
            var (currentStock, oldestReceivedDate) = await GetCurrentStockAndOldestReceivedDate(productId, asOf, cts.Token);
            if (currentStock <= 0)
                return 0;

            if (oldestReceivedDate is null)
                return 0;

            return Math.Max(0, asOf.DayNumber - oldestReceivedDate.Value.DayNumber);
        }

        public async Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf)
        {
            ValidateProductId(productId);

            using var cts = new CancellationTokenSource(OperationTimeout);

            const string sql = @"
                SELECT MAX(txn_datetime::date)
                FROM transactions
                WHERE product_id = @productId
                  AND qty_change < 0
                  AND txn_datetime::date <= @asOf;";

            var latestOutboundDate = await ExecuteScalarDateOnly(sql, productId, asOf, cts.Token);
            if (latestOutboundDate is null)
            {
                var (currentStock, oldestReceivedDate) = await GetCurrentStockAndOldestReceivedDate(productId, asOf, cts.Token);
                if (currentStock <= 0 || oldestReceivedDate is null)
                    return 0;

                return Math.Max(0, asOf.DayNumber - oldestReceivedDate.Value.DayNumber);
            }

            return Math.Max(0, asOf.DayNumber - latestOutboundDate.Value.DayNumber);
        }

        private async Task<int> GetTotalOutboundQty(int productId, DateOnly start, DateOnly end, CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT COALESCE(SUM(ABS(qty_change)), 0)
                FROM transactions
                WHERE product_id = @productId
                  AND qty_change < 0
                  AND txn_datetime::date >= @start
                  AND txn_datetime::date <= @end;";

            await using var conn = await _dataSource.OpenConnectionAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.Add("productId", NpgsqlDbType.Integer).Value = productId;
            cmd.Parameters.Add("start", NpgsqlDbType.Date).Value = start;
            cmd.Parameters.Add("end", NpgsqlDbType.Date).Value = end;

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }

        private async Task<(int CurrentStock, DateOnly? OldestReceivedDate)> GetCurrentStockAndOldestReceivedDate(
            int productId,
            DateOnly asOf,
            CancellationToken cancellationToken)
        {
            const string sql = @"
                SELECT COALESCE(SUM(quantity), 0) AS current_stock,
                       MIN(received_date::date) AS oldest_received_date
                FROM product_batch
                WHERE product_id = @productId
                  AND quantity > 0
                  AND received_date::date <= @asOf;";

            await using var conn = await _dataSource.OpenConnectionAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.Add("productId", NpgsqlDbType.Integer).Value = productId;
            cmd.Parameters.Add("asOf", NpgsqlDbType.Date).Value = asOf;

            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return (0, null);

            var currentStock = reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0));
            var oldestReceivedDate = reader.IsDBNull(1)
                ? (DateOnly?)null
                : reader.GetValue(1) switch
                {
                    DateOnly dateOnly => dateOnly,
                    DateTime dateTime => DateOnly.FromDateTime(dateTime),
                    _ => DateOnly.Parse(reader.GetValue(1).ToString()!)
                };

            return (currentStock, oldestReceivedDate);
        }

        private async Task<DateOnly?> ExecuteScalarDateOnly(
            string sql,
            int productId,
            DateOnly asOf,
            CancellationToken cancellationToken)
        {
            await using var conn = await _dataSource.OpenConnectionAsync(cancellationToken);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.Add("productId", NpgsqlDbType.Integer).Value = productId;
            cmd.Parameters.Add("asOf", NpgsqlDbType.Date).Value = asOf;

            var result = await cmd.ExecuteScalarAsync(cancellationToken);
            if (result == null || result == DBNull.Value)
                return null;

            return result switch
            {
                DateOnly dateOnly => dateOnly,
                DateTime dateTime => DateOnly.FromDateTime(dateTime),
                _ => DateOnly.Parse(result.ToString()!)
            };
        }

        private static void ValidateDateRange(DateOnly start, DateOnly end)
        {
            if (end < start)
                throw new ArgumentException("End date cannot be before start date.");
        }

        private static void ValidateProductId(int productId)
        {
            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");
        }
    }
}
