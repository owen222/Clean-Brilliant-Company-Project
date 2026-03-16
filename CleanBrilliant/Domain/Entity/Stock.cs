namespace CleanBrilliant.Domain.Entity
{
    public class Stock
    {
        private int _productId;
        private int _lowStockThreshold;
        private List<ProductBatch> _batches;
        private List<DefectItem> _defectItems;

        public Stock(int productId, int lowStockThreshold)
        {
            _productId = productId;
            _lowStockThreshold = lowStockThreshold;
            _batches = new List<ProductBatch>();
            _defectItems = new List<DefectItem>();
        }

        // Getters
        public int GetProductID() => _productId;
        public int GetLowStockThreshold() => _lowStockThreshold;
        public IReadOnlyCollection<ProductBatch> GetBatches() => _batches.AsReadOnly();
        public IReadOnlyCollection<DefectItem> GetDefects() => _defectItems.AsReadOnly();

        // Setters
        public void SetLowStockThreshold(int lowStockThreshold) => _lowStockThreshold = lowStockThreshold;
        public void SetBatches(List<ProductBatch> batches) => _batches = batches ?? new List<ProductBatch>();
        public void SetDefects(List<DefectItem> defectItems) => _defectItems = defectItems ?? new List<DefectItem>();

        // Domain behaviour
        public bool IsLowStock() => GetCurrentQuantity() <= _lowStockThreshold;

        public int GetCurrentQuantity()
        {
            return _batches.Sum(b => b.GetQuantity());
        }
    }
}