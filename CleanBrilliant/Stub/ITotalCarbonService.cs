namespace CleanBrilliant.Stub
{
    public interface ITotalCarbonService
    {
        float GetOrderCarbon(int orderID, string countryCode, string postalCode);
        float GetSupplierOrderCarbon(int restockID, string postalCode, string countryCode);
    }
}
