namespace CleanBrilliant.DTO
{
    public class ProductRankingEntry
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalOutboundQty { get; set; }
        public float SalesVelocity { get; set; }
        public int DaysInStock { get; set; }
        public string MovementCategory { get; set; } = string.Empty;
    }
}