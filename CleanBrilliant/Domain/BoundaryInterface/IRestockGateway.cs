using CleanBrilliant.Domain.Entity;
using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IRestockGateway
    {
        Task<DataSet> GetAllRestockOrders();
        Task<DataSet> GetRestockOrderById(int restockOrderId);
        Task<DataSet> GetRestockOrdersBySupplier(int supplierId);

        Task<int> CreateRestockOrder(int productId, int supplierId, int quantity, DateTime orderDate, DateTime expectedDeliveryDate, RestockOrderStatus status);
        Task<bool> UpdateRestockOrder(int restockOrderId, int supplierId, int productId, int quantity, DateTime expectedDeliveryDate);
        Task<bool> UpdateRestockOrderStatus(int restockOrderId, RestockOrderStatus status);
        Task<bool> DeleteRestockOrder(int restockOrderId);
    }
}
