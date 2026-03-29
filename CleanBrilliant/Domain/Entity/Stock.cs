namespace CleanBrilliant.Domain.Entity
{
    public class Stock
    {
        // Private attributes
        private int _productId;
        private int _lowStockThreshold;
        private List<ProductBatch> _batches;

        public Stock(int productId, int lowStockThreshold)
        {
            _productId = productId;
            _lowStockThreshold = lowStockThreshold;
            _batches = [];
        }

        // Private setters
        private void _setProductId(int productId) => _productId = productId;
        private void _setLowStockThreshold(int lowStockThreshold) => _lowStockThreshold = lowStockThreshold;
        private void _setBatches(List<ProductBatch> batches) => _batches = batches ?? [];

        // Public methods to access getters
        public IReadOnlyCollection<ProductBatch> GetBatches() => _batches.AsReadOnly();

        // Public methods to access setters
        public void SetBatches(List<ProductBatch> batches) => _setBatches(batches);
    }
}
