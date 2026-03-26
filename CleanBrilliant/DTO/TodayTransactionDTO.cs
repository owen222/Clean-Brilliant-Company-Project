namespace CleanBrilliant.DTO
{
    public sealed class TodayTransactionDTO
    {
        public int ProductId { get; set; }
        public int? ProductBatchId { get; set; }
        public int QuantityChange { get; set; }
        public int TotalQuantityAfterChange { get; set; }
        public string TransactionType { get; set; } = string.Empty;
    }
}