namespace CleanBrilliant.Domain.Entity
{
    public class SupplierProduct
    {
        public int SupplierProductID { get; private set; }
        public int SupplierID { get; private set; }
        public int ProductID { get; private set; }
        public int LeadTimeDays { get; private set; }
        public decimal UnitCost { get; private set; }

        private SupplierProduct() { }

        public SupplierProduct(int supplierProductID, int supplierID, int productID, int leadTimeDays, decimal unitCost)
        {
            SupplierProductID = supplierProductID;
            SupplierID = supplierID;
            ProductID = productID;
            LeadTimeDays = leadTimeDays;
            UnitCost = unitCost;
        }

        // Domain behaviours
        public void SetSupplierID(int supplierID) => SupplierID = supplierID;
        public void SetProductID(int productID) => ProductID = productID;
        public void SetLeadTimeDays(int leadTimeDays) => LeadTimeDays = leadTimeDays;
        public void SetUnitCost(decimal unitCost) => UnitCost = unitCost;
    }
}
