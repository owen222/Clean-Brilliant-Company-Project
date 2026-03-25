namespace CleanBrilliant.DTO
{
    public class StockDTO
    {
        public int ProductId { get; set; }
        public int LowStockThreshold { get; set; }
        public int CurrentQuantity { get; set; }
        public bool IsLowStock { get; set; }
        public int DefectCount { get; set; }
    }

    public class ProductBatchDTO
    {
        public int SerialBatchId { get; set; }
        public int ProductId { get; set; }
        public DateTime ManufacturingDate { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime ReceivedDate { get; set; }
        public int Quantity { get; set; }
    }

    public class DefectItemDTO
    {
        public int SerialNumberId { get; set; }
        public int ProductId { get; set; }
        public int ProductBatchId { get; set; }
        public decimal Reprice { get; set; }
    }
}