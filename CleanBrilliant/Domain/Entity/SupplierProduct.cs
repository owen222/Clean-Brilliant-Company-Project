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

        // Private setters
        private void _setSupplierId(int supplierId) => _supplierId = supplierId;
        private void _setProductId(int productId) => _productId = productId;
        private void _setLeadTimeDays(int leadTimeDays) => _leadTimeDays = leadTimeDays;
        private void _setUnitCost(decimal unitCost) => _unitCost = unitCost;

        // Public getters
        public int GetSupplierProductId() => _supplierProductId;
        public int GetSupplierId() => _supplierId;
        public int GetProductId() => _productId;
        public int GetLeadTimeDays() => _leadTimeDays;
        public decimal GetUnitCost() => _unitCost;

        // Use-case: UpdateSupplierProduct — mutates the editable fields of a supplier product
        public void UpdateDetails(int leadTimeDays, decimal unitCost)
        {
            _setLeadTimeDays(leadTimeDays);
            _setUnitCost(unitCost);
        }
    }
}
