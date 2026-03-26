using CleanBrilliant.Domain.BoundaryInterface;
using Npgsql;
using NpgsqlTypes;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public sealed class TodayTransactionGateway : ITodayTransactionGateway
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(8);
        private readonly NpgsqlDataSource _dataSource;

        public TodayTransactionGateway(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<DataSet> GetToday()
        {
            const string sql = @"
                SELECT
                    t.txn_id,
                    t.txn_datetime,
                    t.product_id,
                    t.product_batch_id,
                    p.name AS product_name,
                    t.qty_change,
                    t.total_qty_after_change,
                    t.txn_type
                FROM transactions t
                INNER JOIN product p ON p.product_id = t.product_id
                WHERE t.txn_datetime >= CURRENT_DATE
                  AND t.txn_datetime < CURRENT_DATE + INTERVAL '1 day'
                ORDER BY t.txn_datetime DESC, t.txn_id DESC;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetTodayById(int transactionId)
        {
            const string sql = @"
                SELECT
                    t.txn_id,
                    t.txn_datetime,
                    t.product_id,
                    t.product_batch_id,
                    p.name AS product_name,
                    t.qty_change,
                    t.total_qty_after_change,
                    t.txn_type
                FROM transactions t
                INNER JOIN product p ON p.product_id = t.product_id
                WHERE t.txn_id = @id
                  AND t.txn_datetime >= CURRENT_DATE
                  AND t.txn_datetime < CURRENT_DATE + INTERVAL '1 day';";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", transactionId);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<int> Create(int productId, int? productBatchId, int quantityChange, int totalQuantityAfterChange, string transactionType)
        {
            const string sql = @"
                INSERT INTO transactions
                (
                    product_id,
                    product_batch_id,
                    txn_datetime,
                    qty_change,
                    total_qty_after_change,
                    txn_type
                )
                VALUES
                (
                    @productId,
                    @productBatchId,
                    NOW(),
                    @quantityChange,
                    @totalQuantityAfterChange,
                    CAST(@transactionType AS transaction_type)
                )
                RETURNING txn_id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("productId", productId);
            cmd.Parameters.Add("productBatchId", NpgsqlDbType.Integer).Value =
                productBatchId.HasValue ? productBatchId.Value : DBNull.Value;
            cmd.Parameters.AddWithValue("quantityChange", quantityChange);
            cmd.Parameters.AddWithValue("totalQuantityAfterChange", totalQuantityAfterChange);
            cmd.Parameters.AddWithValue("transactionType", transactionType);

            var result = await cmd.ExecuteScalarAsync(cts.Token);
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<bool> Update(int transactionId, int productId, int? productBatchId, int quantityChange, int totalQuantityAfterChange, string transactionType)
        {
            const string sql = @"
                UPDATE transactions
                SET product_id = @productId,
                    product_batch_id = @productBatchId,
                    qty_change = @quantityChange,
                    total_qty_after_change = @totalQuantityAfterChange,
                    txn_type = CAST(@transactionType AS transaction_type)
                WHERE txn_id = @id
                  AND txn_datetime >= CURRENT_DATE
                  AND txn_datetime < CURRENT_DATE + INTERVAL '1 day';";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", transactionId);
            cmd.Parameters.AddWithValue("productId", productId);
            cmd.Parameters.Add("productBatchId", NpgsqlDbType.Integer).Value =
                productBatchId.HasValue ? productBatchId.Value : DBNull.Value;
            cmd.Parameters.AddWithValue("quantityChange", quantityChange);
            cmd.Parameters.AddWithValue("totalQuantityAfterChange", totalQuantityAfterChange);
            cmd.Parameters.AddWithValue("transactionType", transactionType);

            var affected = await cmd.ExecuteNonQueryAsync(cts.Token);
            return affected == 1;
        }

        public async Task<bool> Delete(int transactionId)
        {
            const string sql = @"
                DELETE FROM transactions
                WHERE txn_id = @id
                  AND txn_datetime >= CURRENT_DATE
                  AND txn_datetime < CURRENT_DATE + INTERVAL '1 day';";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", transactionId);

            var affected = await cmd.ExecuteNonQueryAsync(cts.Token);
            return affected == 1;
        }
    }
}