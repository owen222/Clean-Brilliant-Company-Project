namespace CleanBrilliant.Stub
{
    public class TotalCarbonServiceStub : ITotalCarbonService
    {
        public float GetOrderCarbon(int orderID, string countryCode, string postalCode)
        {
            return 0f;
        }

        public float GetSupplierOrderCarbon(int restockID, string postalCode, string countryCode)
        {
            return 0f;
        }
    }
}
