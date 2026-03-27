using CleanBrilliant.Domain.BoundaryInterface;

namespace CleanBrilliant.Stub
{
    public class SupplierAPIClientStub : ISupplierAPIClient
    {
        public bool SendRestockOrderToSupplier(int restockOrderId)
        {
            return true;
        }
    }
}
