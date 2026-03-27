namespace CleanBrilliant.Domain.Entity
{
    public class SupplierProduct
    {
        // Private attributes
        private int _supplierProductId;
        private int _supplierId;
        private int _productId;
        private int _leadTimeDays;
        private decimal _unitCost;

        private SupplierProduct() { }

        public SupplierProduct(int supplierProductId, int supplierId, int productId, int leadTimeDays, decimal unitCost)
        {
            _supplierProductId = supplierProductId;
            _supplierId = supplierId;
            _productId = productId;
            _leadTimeDays = leadTimeDays;
            _unitCost = unitCost;
        }

        // Private getters
        private int _getSupplierProductId() => _supplierProductId;
        private int _getSupplierId() => _supplierId;
        private int _getProductId() => _productId;
        private int _getLeadTimeDays() => _leadTimeDays;
        private decimal _getUnitCost() => _unitCost;

        // Private setters
        private void _setSupplierId(int supplierId) => _supplierId = supplierId;
        private void _setProductId(int productId) => _productId = productId;
        private void _setLeadTimeDays(int leadTimeDays) => _leadTimeDays = leadTimeDays;
        private void _setUnitCost(decimal unitCost) => _unitCost = unitCost;

        // Public methods to access getters
        public int GetSupplierProductId() => _getSupplierProductId();
        public int GetSupplierId() => _getSupplierId();
        public int GetProductId() => _getProductId();
        public int GetLeadTimeDays() => _getLeadTimeDays();
        public decimal GetUnitCost() => _getUnitCost();

        // Public methods to access setters
        public void SetSupplierId(int supplierId) => _setSupplierId(supplierId);
        public void SetProductId(int productId) => _setProductId(productId);
        public void SetLeadTimeDays(int leadTimeDays) => _setLeadTimeDays(leadTimeDays);
        public void SetUnitCost(decimal unitCost) => _setUnitCost(unitCost);
    }
}
