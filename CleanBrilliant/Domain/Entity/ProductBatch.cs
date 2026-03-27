namespace CleanBrilliant.Domain.Entity
{
    public class ProductBatch
    {
        // Private attributes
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

        // Private getters
        private int _getSerialBatchID() => _serialBatchID;
        private int _getProductID() => _productID;
        private DateTime _getManufacturingDate() => _manufacturingDate;
        private DateTime _getExpiryDate() => _expiryDate;
        private DateTime _getReceivedDate() => _receivedDate;
        private int _getQuantity() => _quantity;
        private List<DefectItem> _getDefectItems() => _defectItems;

        // Private setters
        private void _setProductID(int productID) => _productID = productID;
        private void _setManufacturingDate(DateTime manufacturingDate) => _manufacturingDate = manufacturingDate;
        private void _setExpiryDate(DateTime expiryDate) => _expiryDate = expiryDate;
        private void _setReceivedDate(DateTime receivedDate) => _receivedDate = receivedDate;
        private void _setQuantity(int quantity) => _quantity = quantity;
        private void _setDefectItems(List<DefectItem> defectItems) => _defectItems = defectItems ?? new List<DefectItem>();

        // Public methods to access getters
        public int GetSerialBatchID() => _getSerialBatchID();
        public int GetProductID() => _getProductID();
        public DateTime GetManufacturingDate() => _getManufacturingDate();
        public DateTime GetExpiryDate() => _getExpiryDate();
        public DateTime GetReceivedDate() => _getReceivedDate();
        public int GetQuantity() => _getQuantity();
        public IReadOnlyCollection<DefectItem> GetDefectItems() => _getDefectItems().AsReadOnly();

        // Public methods to access setters

        public void SetDefectItems(List<DefectItem> defectItems) => _setDefectItems(defectItems);

        // Domain behaviour
   
    }
}
