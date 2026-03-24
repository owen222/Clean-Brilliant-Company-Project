using System;

namespace CleanBrilliant.Domain.Entity
{
    public enum TransactionType
    {
        Sale,
        Restock,
        Refund
    }

    public static class TransactionTypeExtensions
    {
        public static string ToPostgresString(this TransactionType transactionType)
        {
            return transactionType switch
            {
                TransactionType.Sale => "SALE",
                TransactionType.Restock => "RESTOCK",
                TransactionType.Refund => "REFUND",
                _ => throw new ArgumentOutOfRangeException(nameof(transactionType))
            };
        }

        public static string ToDisplayString(this TransactionType transactionType)
        {
            return transactionType switch
            {
                TransactionType.Sale => "Sale",
                TransactionType.Restock => "Restock",
                TransactionType.Refund => "Refund",
                _ => throw new ArgumentOutOfRangeException(nameof(transactionType))
            };
        }

        public static TransactionType ParseTransactionType(string value)
        {
            return value.Trim().ToUpperInvariant() switch
            {
                "SALE" => TransactionType.Sale,
                "RESTOCK" => TransactionType.Restock,
                "REFUND" => TransactionType.Refund,
                _ => throw new ArgumentException($"Unknown transaction type: {value}")
            };
        }
    }

    public sealed class Transaction
    {
        public int TransactionId { get; private set; }
        public DateTime Timestamp { get; private set; }
        public int ProductId { get; private set; }
        public int? ProductItemId { get; private set; }
        public int QuantityChange { get; private set; }
        public int TotalQtyAfterChange { get; private set; }
        public int ReportId { get; private set; }
        public TransactionType TransactionType { get; private set; }
        public string ProductName { get; private set; }

        private Transaction()
        {
            ProductName = string.Empty;
        }

        public Transaction(
            int transactionID,
            DateTime timeStamp,
            int productID,
            int? productItemID,
            int quantityChange,
            int totalQuantityAfterChange,
            TransactionType transactionType,
            string productName = "",
            int reportID = 0)
        {
            TransactionId = transactionID;
            Timestamp = timeStamp;
            ProductId = productID;
            ProductItemId = productItemID;
            QuantityChange = quantityChange;
            TotalQtyAfterChange = totalQuantityAfterChange;
            TransactionType = transactionType;
            ProductName = productName ?? string.Empty;
            ReportId = reportID;
        }

        public int GetTransactionID() => TransactionId;
        public void SetTransactionID(int id) => TransactionId = id;

        public DateTime GetTimeStamp() => Timestamp;
        public void SetTimeStamp(DateTime timestamp) => Timestamp = timestamp;

        public int GetProductID() => ProductId;
        public void SetProductID(int id) => ProductId = id;

        public int? GetProductItemID() => ProductItemId;
        public void SetProductItemID(int? id) => ProductItemId = id;

        public int GetQuantityChange() => QuantityChange;
        public void SetQuantityChange(int change) => QuantityChange = change;

        public int GetTotalQuantityAfterChange() => TotalQtyAfterChange;
        public void SetTotalQuantityAfterChange(int total) => TotalQtyAfterChange = total;

        public int GetReportID() => ReportId;
        public void SetReportID(int id) => ReportId = id;

        public TransactionType GetTransactionType() => TransactionType;
        public void SetTransactionType(TransactionType type) => TransactionType = type;

        public string GetProductName() => ProductName;
        public void SetProductName(string name) => ProductName = name ?? string.Empty;
    }
}