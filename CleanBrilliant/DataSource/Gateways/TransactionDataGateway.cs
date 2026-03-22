using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using NpgsqlTypes;

namespace CleanBrilliant.Data.Gateways
{
    public sealed class TransactionDataGateway : ITransactionDataGateway
    {
        private readonly string _connString;

        public TransactionDataGateway(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }

        public async Task<Transaction?> FindById(int transactionId)
        {
            const string sql = @"
                SELECT
                    t.txn_id,
                    t.txn_datetime,
                    t.product_id,
                    t.product_batch_id,
                    t.qty_change,
                    t.total_qty_after_change,
                    t.txn_type,
                    p.name AS product_name
                FROM transactions t
                INNER JOIN product p
                    ON p.product_id = t.product_id
                WHERE t.txn_id = @transactionId;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("transactionId", transactionId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                return null;

            return MapTransaction(reader);
        }

        public async Task<List<Transaction>> FindByProductAndDate(int productId, DateTime start, DateTime end)
        {
            const string sql = @"
                SELECT
                    t.txn_id,
                    t.txn_datetime,
                    t.product_id,
                    t.product_batch_id,
                    t.qty_change,
                    t.total_qty_after_change,
                    t.txn_type,
                    p.name AS product_name
                FROM transactions t
                INNER JOIN product p
                    ON p.product_id = t.product_id
                WHERE t.product_id = @productId
                  AND t.txn_datetime >= @start
                  AND t.txn_datetime < @end
                ORDER BY t.txn_datetime DESC, t.txn_id DESC;";

            return await ReadTransactions(
                sql,
                new NpgsqlParameter("productId", productId),
                new NpgsqlParameter("start", start),
                new NpgsqlParameter("end", end)
            );
        }

        public async Task<List<Transaction>> FindByDateRange(DateTime start, DateTime end)
        {
            const string sql = @"
                SELECT
                    t.txn_id,
                    t.txn_datetime,
                    t.product_id,
                    t.product_batch_id,
                    t.qty_change,
                    t.total_qty_after_change,
                    t.txn_type,
                    p.name AS product_name
                FROM transactions t
                INNER JOIN product p
                    ON p.product_id = t.product_id
                WHERE t.txn_datetime >= @start
                  AND t.txn_datetime < @end
                ORDER BY t.txn_datetime DESC, t.txn_id DESC;";

            return await ReadTransactions(
                sql,
                new NpgsqlParameter("start", start),
                new NpgsqlParameter("end", end)
            );
        }

        public Task<List<Transaction>> FindByTypeAndStatus(string type, string status)
        {
            throw new NotSupportedException(
                "The current transactions table has txn_type but no status column. " +
                "This method does not map to the provided schema."
            );
        }

        public async Task<int> Insert(Transaction transaction)
        {
            const string sql = @"
                INSERT INTO transactions (
                    product_id,
                    product_batch_id,
                    txn_datetime,
                    qty_change,
                    total_qty_after_change,
                    txn_type
                )
                VALUES (
                    @productId,
                    @productBatchId,
                    @txnDateTime,
                    @qtyChange,
                    @totalQtyAfterChange,
                    CAST(@txnType AS transaction_type)
                )
                RETURNING txn_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", transaction.GetProductID());
            cmd.Parameters.Add("productBatchId", NpgsqlDbType.Integer).Value =
                transaction.GetProductItemID().HasValue
                    ? transaction.GetProductItemID()!.Value
                    : DBNull.Value;
            cmd.Parameters.AddWithValue("txnDateTime", transaction.GetTimeStamp());
            cmd.Parameters.AddWithValue("qtyChange", transaction.GetQuantityChange());
            cmd.Parameters.AddWithValue("totalQtyAfterChange", transaction.GetTotalQuantityAfterChange());
            cmd.Parameters.AddWithValue("txnType", transaction.GetTransactionType().ToPostgresString());

            var result = await cmd.ExecuteScalarAsync();
            var transactionId = result == null ? 0 : Convert.ToInt32(result);
            transaction.SetTransactionID(transactionId);

            return transactionId;
        }

        public async Task Update(Transaction transaction)
        {
            const string sql = @"
                UPDATE transactions
                SET product_id = @productId,
                    product_batch_id = @productBatchId,
                    txn_datetime = @txnDateTime,
                    qty_change = @qtyChange,
                    total_qty_after_change = @totalQtyAfterChange,
                    txn_type = CAST(@txnType AS transaction_type)
                WHERE txn_id = @transactionId;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("transactionId", transaction.GetTransactionID());
            cmd.Parameters.AddWithValue("productId", transaction.GetProductID());
            cmd.Parameters.Add("productBatchId", NpgsqlDbType.Integer).Value =
                transaction.GetProductItemID().HasValue
                    ? transaction.GetProductItemID()!.Value
                    : DBNull.Value;
            cmd.Parameters.AddWithValue("txnDateTime", transaction.GetTimeStamp());
            cmd.Parameters.AddWithValue("qtyChange", transaction.GetQuantityChange());
            cmd.Parameters.AddWithValue("totalQtyAfterChange", transaction.GetTotalQuantityAfterChange());
            cmd.Parameters.AddWithValue("txnType", transaction.GetTransactionType().ToPostgresString());

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task Delete(int transactionId)
        {
            const string sql = @"
                DELETE FROM transactions
                WHERE txn_id = @transactionId;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("transactionId", transactionId);

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task<List<Transaction>> ReadTransactions(string sql, params NpgsqlParameter[] parameters)
        {
            var list = new List<Transaction>();

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddRange(parameters);

            await using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(MapTransaction(reader));
            }

            return list;
        }

        private static Transaction MapTransaction(NpgsqlDataReader reader)
        {
            var productBatchOrdinal = reader.GetOrdinal("product_batch_id");
            int? productBatchId = reader.IsDBNull(productBatchOrdinal)
                ? null
                : reader.GetInt32(productBatchOrdinal);

            var transactionTypeString = reader["txn_type"]?.ToString() ?? "SALE";

            return new Transaction(
                transactionID: reader.GetInt32(reader.GetOrdinal("txn_id")),
                timeStamp: reader.GetDateTime(reader.GetOrdinal("txn_datetime")),
                productID: reader.GetInt32(reader.GetOrdinal("product_id")),
                productItemID: productBatchId,
                quantityChange: reader.GetInt32(reader.GetOrdinal("qty_change")),
                totalQuantityAfterChange: reader.GetInt32(reader.GetOrdinal("total_qty_after_change")),
                transactionType: TransactionTypeExtensions.ParseTransactionType(transactionTypeString),
                productName: reader["product_name"]?.ToString() ?? string.Empty
            );
        }
    }
}