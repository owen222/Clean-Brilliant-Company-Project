namespace CleanBrilliant.Domain.Entity
{
    public class ProductBatch
    {
        private int _serialBatchID;
        private int _productID;
        private DateTime _manufacturingDate;
        private DateTime _expiryDate;
        private DateTime _receivedDate;
        private int _quantity;
        private List<DefectItem> _defectItems;

        public ProductBatch(int serialBatchID, int productID, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            _serialBatchID = serialBatchID;
            _productID = productID;
            _manufacturingDate = manufacturingDate;
            _expiryDate = expiryDate;
            _receivedDate = receivedDate;
            _quantity = quantity;
            _defectItems = new List<DefectItem>();
        }

        // Private setter
        private void _setDefectItems(List<DefectItem> defectItems) => _defectItems = defectItems ?? new List<DefectItem>();
 
        // Public getters
        public int GetSerialBatchID() => _serialBatchID;
        public int GetProductID() => _productID;
        public DateTime GetManufacturingDate() => _manufacturingDate;
        public DateTime GetExpiryDate() => _expiryDate;
        public DateTime GetReceivedDate() => _receivedDate;
        public int GetQuantity() => _quantity;
        public IReadOnlyCollection<DefectItem> GetDefectItems() => _defectItems.AsReadOnly();
 
        // Use-case: GetStockEntity — attach defect items to the batch
        public void SetDefectItems(List<DefectItem> defectItems) => _setDefectItems(defectItems);
    }
}
