namespace CleanBrilliant.Domain.Entity
{
    public class Stock
    {
        public int ProductId { get; private set; }
        public int LowStockThreshold { get; private set; }
        private List<ProductBatch> _batches;
        private List<DefectItem> _defectItems;
        public IReadOnlyCollection<ProductBatch> Batches => _batches.AsReadOnly();
        public IReadOnlyCollection<DefectItem> DefectItems => _defectItems.AsReadOnly();

        public Stock(int productId, int lowStockThreshold)
        {
            ProductId = productId;
            LowStockThreshold = lowStockThreshold;
            _batches = new List<ProductBatch>();
            _defectItems = new List<DefectItem>();
        }

        // Domain behaviours
        public int GetProductID() => ProductId;
        public int GetLowStockThreshold() => LowStockThreshold;
        public IReadOnlyCollection<ProductBatch> GetBatches() => Batches;
        
        public void SetLowStockThreshold(int lowStockThreshold) => LowStockThreshold = lowStockThreshold;
        public void SetBatches(List<ProductBatch> batches) => _batches = batches ?? new List<ProductBatch>();
        public void SetDefects(List<DefectItem> defectItems) => _defectItems = defectItems ?? new List<DefectItem>();




        public bool IsLowStock() => GetCurrentQuantity() <= LowStockThreshold;

        public int GetCurrentQuantity()
        {
            return _batches.Sum(b => b.GetQuantity());
        }
    }
}