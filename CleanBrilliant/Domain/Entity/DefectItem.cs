namespace CleanBrilliant.Domain.Entity
{
    public class DefectItem
    {
        private int _serialNumberID;
        private int _productID;
        private int _productBatchID;
        private decimal _repricing;

        public DefectItem(int serialNumberID, int productID, int productBatchID, decimal repricing)
        {
            _serialNumberID = serialNumberID;
            _productID = productID;
            _productBatchID = productBatchID;
            _repricing = repricing;
        }

        // Getters
        public int GetSerialNumberID() => _serialNumberID;
        public int GetProductID() => _productID;
        public int GetProductBatchID() => _productBatchID;
        public decimal GetRepricing() => _repricing;

        // Setters
        public void SetSerialNumberID(int serialNumberID) => _serialNumberID = serialNumberID;
        public void SetProductID(int productID) => _productID = productID;
        public void SetProductBatchID(int batchID) => _productBatchID = batchID;
        public void SetRepricing(decimal repricing) => _repricing = repricing;
    }
}