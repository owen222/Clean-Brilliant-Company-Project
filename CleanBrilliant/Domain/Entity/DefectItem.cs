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

        // Private getters
        private int _getSerialNumberID() => _serialNumberID;
        private int _getProductID() => _productID;
        private int _getProductBatchID() => _productBatchID;
        private decimal _getRepricing() => _repricing;

        // Private setters
        private void _setSerialNumberID(int serialNumberID) => _serialNumberID = serialNumberID;
        private void _setProductID(int productID) => _productID = productID;
        private void _setProductBatchID(int productBatchID) => _productBatchID = productBatchID;
        private void _setRepricing(decimal repricing) => _repricing = repricing;

        // Public methods to access getters
        public int GetSerialNumberID() => _getSerialNumberID();
        public int GetProductID() => _getProductID();
        public int GetProductBatchID() => _getProductBatchID();
        public decimal GetRepricing() => _getRepricing();

        // Public methods to access setters
       
    }
}