namespace CleanBrilliant.Domain.Entity
{
    public class Stock
    {
        private int _productId;
        private int _lowStockThreshold;
        private List<ProductBatch> _batches;

        public Stock(int productId, int lowStockThreshold)
        {
            _productId = productId;
            _lowStockThreshold = lowStockThreshold;
            _batches = new List<ProductBatch>();
        }

        // Getters
        public int GetProductID() => _productId;
        public int GetLowStockThreshold() => _lowStockThreshold;
        public IReadOnlyCollection<ProductBatch> GetBatches() => _batches.AsReadOnly();

        // Setters
        public void SetLowStockThreshold(int lowStockThreshold) => _lowStockThreshold = lowStockThreshold;
        public void SetBatches(List<ProductBatch> batches) => _batches = batches ?? new List<ProductBatch>();

        // Domain behaviour
        public bool IsLowStock() => GetCurrentQuantity() <= _lowStockThreshold;

        public int GetCurrentQuantity()
        {
            return _batches.Sum(b => b.GetQuantity());
        }

        public IEnumerable<DefectItem> GetAllDefects()
        {
            // flatten all defects across all batches
            return _batches.SelectMany(b => b.GetDefectItems());
        }
    }
}