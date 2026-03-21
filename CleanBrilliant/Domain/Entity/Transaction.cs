using CleanBrilliant.Domain.Enums;

namespace CleanBrilliant.Domain.Entity
{
    public class Transaction
    {
        public int TransactionId { get; set; }
        public int ProductId { get; set; }
        public int ProductItemId { get; set; }   // maps to product_batch_id
        public DateTime Timestamp { get; set; }  // maps to txn_datetime
        public int QuantityChange { get; set; }  // maps to qty_change
        public int TotalQtyAfterChange { get; set; } // maps to total_qty_after_change
        public TransactionType TransactionType { get; set; } // maps to txn_type

        public Transaction() { }

        public Transaction(
            int transactionId,
            int productId,
            int productItemId,
            DateTime timestamp,
            int quantityChange,
            int totalQtyAfterChange,
            TransactionType transactionType)
        {
            TransactionId = transactionId;
            ProductId = productId;
            ProductItemId = productItemId;
            Timestamp = timestamp;
            QuantityChange = quantityChange;
            TotalQtyAfterChange = totalQtyAfterChange;
            TransactionType = transactionType;
        }

        public string GetTransactionDetails()
        {
            return $"{TransactionType} - Product: {ProductId}, Quantity: {QuantityChange}";
        }
    }
}