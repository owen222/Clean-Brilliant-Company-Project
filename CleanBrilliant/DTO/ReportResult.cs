namespace CleanBrilliant.DTO
{
    public sealed class ReportResult
    {
        public int TransactionId { get; set; }
        public DateTime Timestamp { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int QuantityChange { get; set; }
        public int TotalQuantityAfterChange { get; set; }
        public string Type { get; set; } = string.Empty;
    }
}