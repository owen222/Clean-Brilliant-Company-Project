namespace CleanBrilliant.Domain.Entity
{
    public class DashboardSummary
    {
        public int SummaryId { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public int TotalTransactions { get; set; }
        public int StockoutCount { get; set; }
        public int LowStockCount { get; set; }

        public DashboardSummary() { }
    }
}