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
        private int transactionID;
        private DateTime timeStamp;
        private int productID;
        private int? productItemID;
        private int quantityChange;
        private int totalQuantityAfterChange;
        private int reportID;
        private TransactionType transactionType;
        private string productName;

        private Transaction()
        {
            productName = string.Empty;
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
            this.transactionID = transactionID;
            this.timeStamp = timeStamp;
            this.productID = productID;
            this.productItemID = productItemID;
            this.quantityChange = quantityChange;
            this.totalQuantityAfterChange = totalQuantityAfterChange;
            this.transactionType = transactionType;
            this.productName = productName ?? string.Empty;
            this.reportID = reportID;
        }

        public int GetTransactionID() => transactionID;
        public void SetTransactionID(int id) => transactionID = id;

        public DateTime GetTimeStamp() => timeStamp;
        public void SetTimeStamp(DateTime timestamp) => timeStamp = timestamp;

        public int GetProductID() => productID;
        public void SetProductID(int id) => productID = id;

        public int? GetProductItemID() => productItemID;
        public void SetProductItemID(int? id) => productItemID = id;

        public int GetQuantityChange() => quantityChange;
        public void SetQuantityChange(int change) => quantityChange = change;

        public int GetTotalQuantityAfterChange() => totalQuantityAfterChange;
        public void SetTotalQuantityAfterChange(int total) => totalQuantityAfterChange = total;

        public int GetReportID() => reportID;
        public void SetReportID(int id) => reportID = id;

        public TransactionType GetTransactionType() => transactionType;
        public void SetTransactionType(TransactionType type) => transactionType = type;

        public string GetProductName() => productName;
        public void SetProductName(string name) => productName = name ?? string.Empty;
    }
}