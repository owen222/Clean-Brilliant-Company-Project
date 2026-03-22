namespace CleanBrilliant.Domain.Entity
{
    public sealed class ProductRankingEntry
    {
        public int ProductId { get; init; }
        public string ProductName { get; init; } = string.Empty;
        public decimal SalesVelocity { get; init; }
        public int DaysInStock { get; init; }
        public MovementCategory MovementCategory { get; init; }
        public int Rank { get; init; }
        public int DaysSinceLastOutbound { get; init; }
    }
}
