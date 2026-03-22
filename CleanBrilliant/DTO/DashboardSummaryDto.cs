namespace CleanBrilliant.DTO
{
    public class DashboardSummaryDto
    {
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; }
        public int TotalTransactions { get; set; }
        public int StockoutCount { get; set; }
        public int LowStockCount { get; set; }
    }
}