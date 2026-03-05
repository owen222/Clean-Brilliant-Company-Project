namespace CleanBrilliant.Domain.Entity
{
    public class ProductBatch
    {
        public int SerialBatchID { get; private set; }
        public int ProductID { get; private set; }
        public DateTime ManufacturingDate { get; private set; }
        public DateTime ExpiryDate { get; private set; }
        public DateTime ReceivedDate { get; private set; }
        public int Quantity { get; private set; }

        public ProductBatch(int serialBatchID, int productID, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            SerialBatchID = serialBatchID;
            ProductID = productID;
            ManufacturingDate = manufacturingDate;
            ExpiryDate = expiryDate;
            ReceivedDate = receivedDate;
            Quantity = quantity;
        }

        // Domain behaviours
        public int GetSerialBatchID() => SerialBatchID;
        public int GetProductID() => ProductID;
        public DateTime GetManufacturingDate() => ManufacturingDate;
        public DateTime GetExpiryDate() => ExpiryDate;
        public DateTime GetReceivedDate() => ReceivedDate;
        public int GetQuantity() => Quantity;

        public void SetProductID(int productID) => ProductID = productID;
        public void SetManufacturingDate(DateTime manufacturingDate) => ManufacturingDate = manufacturingDate;
        public void SetExpiryDate(DateTime expiryDate) => ExpiryDate = expiryDate;
        public void SetReceivedDate(DateTime receivedDate) => ReceivedDate = receivedDate;
        public void SetQuantity(int quantity) => Quantity = quantity;
    }
}