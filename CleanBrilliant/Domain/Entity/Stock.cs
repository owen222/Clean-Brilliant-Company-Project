namespace CleanBrilliant.Domain.Entity
{
    public class Stock
    {
        private int ProductId { get; set; }
        private int LowStockThreshold { get; set; }
        private List<ProductBatch> Batches { get; set; }

        public Stock(int productId, int lowStockThreshold)
        {
            ProductId = productId;
            LowStockThreshold = lowStockThreshold;
            Batches = [];
        }

        // Getters
        public int GetProductID() => ProductId;
        public int GetLowStockThreshold() => LowStockThreshold;
        public IReadOnlyCollection<ProductBatch> GetBatches() => Batches.AsReadOnly();

        // Setters
        public void SetLowStockThreshold(int lowStockThreshold) => LowStockThreshold = lowStockThreshold;
        public void SetBatches(List<ProductBatch> batches) => Batches = batches ?? [];

        // Domain behaviour
        public bool IsLowStock() => GetCurrentQuantity() <= LowStockThreshold;

        public int GetCurrentQuantity()
        {
            return Batches.Sum(b => b.GetQuantity());
        }

        public IEnumerable<DefectItem> GetAllDefects()
        {
            // flatten all defects across all batches
            return Batches.SelectMany(b => b.GetDefectItems());
        }
    }
}
