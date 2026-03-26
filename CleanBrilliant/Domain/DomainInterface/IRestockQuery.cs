using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockQuery
    {
        Task<int> GetRestockCountBySupplier(int supplierId);
        Task<int> GetCurrentReceivedQuantity(int restockOrderId);
    }
}

