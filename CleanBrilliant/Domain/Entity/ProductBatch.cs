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

        public ProductBatch(int serialBatchID, int productID, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            _serialBatchID = serialBatchID;
            _productID = productID;
            _manufacturingDate = manufacturingDate;
            _expiryDate = expiryDate;
            _receivedDate = receivedDate;
            _quantity = quantity;
        }

        // Getters
        public int GetSerialBatchID() => _serialBatchID;
        public int GetProductID() => _productID;
        public DateTime GetManufacturingDate() => _manufacturingDate;
        public DateTime GetExpiryDate() => _expiryDate;
        public DateTime GetReceivedDate() => _receivedDate;
        public int GetQuantity() => _quantity;

        // Setters
        public void SetProductID(int productID) => _productID = productID;
        public void SetManufacturingDate(DateTime manufacturingDate) => _manufacturingDate = manufacturingDate;
        public void SetExpiryDate(DateTime expiryDate) => _expiryDate = expiryDate;
        public void SetReceivedDate(DateTime receivedDate) => _receivedDate = receivedDate;
        public void SetQuantity(int quantity) => _quantity = quantity;
    }
}