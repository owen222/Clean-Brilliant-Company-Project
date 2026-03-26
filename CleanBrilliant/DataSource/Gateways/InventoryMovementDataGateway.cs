using CleanBrilliant.Domain.BoundaryInterface;
using Npgsql;
using NpgsqlTypes;

namespace CleanBrilliant.DataSource.Gateways
{
    public sealed class InventoryMovementDataGateway : IInventoryMovementDataQuery
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(20);

        private readonly NpgsqlDataSource _dataSource;

        public InventoryMovementDataGateway(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<IReadOnlyList<int>> ListStockedProductIds(DateOnly asOf)
        {
            const string sql = @"
                SELECT product_id
                FROM product_batch
                WHERE received_date::date <= @asOf
                GROUP BY product_id
                HAVING COALESCE(SUM(quantity), 0) > 0
                ORDER BY product_id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.Add("asOf", NpgsqlDbType.Date).Value = asOf;

            await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
            var productIds = new List<int>();

            while (await reader.ReadAsync(cts.Token))
            {
                productIds.Add(reader.GetInt32(0));
            }

            return productIds;
        }

        public async Task<(int TotalOutboundQty, int CurrentStock, DateOnly? OldestReceivedDate, DateOnly? LatestOutboundDate)> GetMetricInputs(
            int productId,
            DateOnly startDate,
            DateOnly endDate)
        {
            const string sql = @"
                WITH outbound_totals AS (
                    SELECT COALESCE(SUM(ABS(qty_change)), 0) AS total_outbound_qty,
                           MAX(txn_datetime::date) AS latest_outbound_date
                    FROM transactions
                    WHERE product_id = @productId
                      AND qty_change < 0
                      AND txn_datetime::date <= @endDate
                ),
                current_stock AS (
                    SELECT COALESCE(SUM(quantity), 0) AS current_stock,
                           MIN(received_date::date) AS oldest_received_date
                    FROM product_batch
                    WHERE product_id = @productId
                      AND quantity > 0
                      AND received_date::date <= @endDate
                ),
                period_outbound AS (
                    SELECT COALESCE(SUM(ABS(qty_change)), 0) AS period_outbound_qty
                    FROM transactions
                    WHERE product_id = @productId
                      AND qty_change < 0
                      AND txn_datetime::date >= @startDate
                      AND txn_datetime::date <= @endDate
                )
                SELECT period_outbound.period_outbound_qty,
                       current_stock.current_stock,
                       current_stock.oldest_received_date,
                       outbound_totals.latest_outbound_date
                FROM outbound_totals
                CROSS JOIN current_stock
                CROSS JOIN period_outbound;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.Add("productId", NpgsqlDbType.Integer).Value = productId;
            cmd.Parameters.Add("startDate", NpgsqlDbType.Date).Value = startDate;
            cmd.Parameters.Add("endDate", NpgsqlDbType.Date).Value = endDate;

            await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
            if (!await reader.ReadAsync(cts.Token))
                return (0, 0, null, null);

            return (
                reader.IsDBNull(0) ? 0 : Convert.ToInt32(reader.GetValue(0)),
                reader.IsDBNull(1) ? 0 : Convert.ToInt32(reader.GetValue(1)),
                ReadDateOnly(reader, 2),
                ReadDateOnly(reader, 3));
        }

        private static DateOnly? ReadDateOnly(NpgsqlDataReader reader, int ordinal)
        {
            if (reader.IsDBNull(ordinal))
                return null;

            return reader.GetValue(ordinal) switch
            {
                DateOnly dateOnly => dateOnly,
                DateTime dateTime => DateOnly.FromDateTime(dateTime),
                _ => DateOnly.Parse(reader.GetValue(ordinal).ToString()!)
            };
        }
    }
}
