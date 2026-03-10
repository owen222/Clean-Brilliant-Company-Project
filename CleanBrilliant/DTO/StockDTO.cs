namespace CleanBrilliant.DTO
{
    public class StockDTO
    {
        public int ProductId { get; set; }
        public int LowStockThreshold { get; set; }
        public int CurrentQuantity { get; set; }
        public bool IsLowStock { get; set; }
    }
}