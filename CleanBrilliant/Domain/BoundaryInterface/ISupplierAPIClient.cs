namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ISupplierAPIClient
    {
        bool SendRestockOrderToSupplier(int restockOrderId);
    }
}
