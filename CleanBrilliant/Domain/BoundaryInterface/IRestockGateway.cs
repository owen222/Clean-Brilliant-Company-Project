using CleanBrilliant.Domain.Entity;
using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IRestockGateway
    {
        Task<DataSet> GetAllRestockOrders();
        Task<DataSet> GetRestockOrderById(int restockOrderId);
        Task<DataSet> GetRestockOrdersBySupplier(int supplierId);

        Task<int> CreateRestockOrder(RestockOrder order);
        Task<bool> UpdateRestockOrderStatus(int restockOrderId, RestockOrderStatus status);
        Task<bool> DeleteRestockOrder(int restockOrderId);

    }
}