namespace CleanBrilliant.DTO
{
    public class SupplierProductDTO
    {
        public int SupplierProductID { get; }
        public int SupplierID { get; }
        public int ProductID { get; }
        public int LeadTimeDays { get; }
        public decimal UnitCost { get; }

        public SupplierProductDTO(int supplierProductID, int supplierID, int productID, int leadTimeDays, decimal unitCost)
        {
            SupplierProductID = supplierProductID;
            SupplierID = supplierID;
            ProductID = productID;
            LeadTimeDays = leadTimeDays;
            UnitCost = unitCost;
        }
    }
}
