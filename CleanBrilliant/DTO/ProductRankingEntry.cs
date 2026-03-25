namespace CleanBrilliant.DTO
{
    public class ProductRankingEntry
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalOutboundQty { get; set; }
        public decimal SalesVelocity { get; set; }
        public DateOnly? LastOutboundDate { get; set; }
        public int CurrentStock { get; set; }
        public int DaysInStock { get; set; }
        public string MovementCategory { get; set; } = string.Empty;
        public int Rank { get; set; }
        public int DaysSinceLastOutbound { get; set; }
    }
}
