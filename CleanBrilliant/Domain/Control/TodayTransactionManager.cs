using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    public sealed class TodayTransactionManager
    {
        private readonly ITodayTransactionGateway _gateway;

        public TodayTransactionManager(ITodayTransactionGateway gateway)
        {
            _gateway = gateway;
        }

        public async Task<List<Transaction>> ListTodayTransactions()
        {
            var list = new List<Transaction>();
            var ds = await _gateway.GetToday();

            if (ds.Tables.Count == 0)
                return list;

            foreach (DataRow row in ds.Tables[0].Rows)
            {
                list.Add(MapRowToTransaction(row));
            }

            return list;
        }

        public async Task<Transaction> GetTodayTransaction(int transactionId)
        {
            var ds = await _gateway.GetTodayById(transactionId);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                throw new KeyNotFoundException($"Today's transaction not found: {transactionId}");

            return MapRowToTransaction(ds.Tables[0].Rows[0]);
        }

        public async Task<int> CreateTransaction(TodayTransactionDTO dto)
        {
            Validate(dto);

            return await _gateway.Create(
                dto.ProductId,
                dto.ProductBatchId,
                dto.QuantityChange,
                dto.TotalQuantityAfterChange,
                NormalizeType(dto.TransactionType));
        }

        public async Task UpdateTransaction(int transactionId, TodayTransactionDTO dto)
        {
            Validate(dto);

            var updated = await _gateway.Update(
                transactionId,
                dto.ProductId,
                dto.ProductBatchId,
                dto.QuantityChange,
                dto.TotalQuantityAfterChange,
                NormalizeType(dto.TransactionType));

            if (!updated)
                throw new InvalidOperationException($"Transaction with ID {transactionId} was not found for today.");
        }

        public async Task DeleteTransaction(int transactionId)
        {
            var deleted = await _gateway.Delete(transactionId);

            if (!deleted)
                throw new InvalidOperationException($"Transaction with ID {transactionId} was not found for today.");
        }

        private static void Validate(TodayTransactionDTO dto)
        {
            if (dto.ProductId <= 0)
                throw new ArgumentException("Product ID must be greater than 0.");

            if (dto.TotalQuantityAfterChange < 0)
                throw new ArgumentException("Total quantity after change cannot be negative.");

            _ = NormalizeType(dto.TransactionType);
        }

        private static string NormalizeType(string transactionType)
        {
            return (transactionType ?? string.Empty).Trim().ToUpperInvariant() switch
            {
                "SALE" => "SALE",
                "RESTOCK" => "RESTOCK",
                "REFUND" => "REFUND",
                _ => throw new ArgumentException("Transaction type must be SALE, RESTOCK, or REFUND.")
            };
        }

        private static Transaction MapRowToTransaction(DataRow row)
        {
            return new Transaction(
                transactionID: Convert.ToInt32(row["txn_id"]),
                timeStamp: Convert.ToDateTime(row["txn_datetime"]),
                productID: Convert.ToInt32(row["product_id"]),
                productItemID: row["product_batch_id"] == DBNull.Value ? null : Convert.ToInt32(row["product_batch_id"]),
                quantityChange: Convert.ToInt32(row["qty_change"]),
                totalQuantityAfterChange: Convert.ToInt32(row["total_qty_after_change"]),
                transactionType: TransactionTypeExtensions.ParseTransactionType(row["txn_type"]?.ToString() ?? "SALE"),
                productName: row["product_name"]?.ToString() ?? string.Empty
            );
        }
    }
}