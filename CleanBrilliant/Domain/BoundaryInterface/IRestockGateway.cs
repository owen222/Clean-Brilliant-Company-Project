using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IRestockGateway
    {
        // Restock Orders 
        Task<IReadOnlyList<RestockOrder>> GetAllRestockOrdersAsync();
        Task<RestockOrder?> GetRestockOrderByIdAsync(int restockOrderId);
        Task<IReadOnlyList<RestockOrder>> GetRestockOrdersBySupplierAsync(int supplierId);

        Task<int> CreateRestockOrderAsync(RestockOrder order);

        Task<bool> UpdateRestockOrderStatusAsync(int restockOrderId, RestockOrderStatus status);
        Task<bool> DeleteRestockOrderAsync(int restockOrderId);

        // Inbound Stock 
        Task<int> CreateInboundStockAsync(InboundStock inbound);
        Task<IReadOnlyList<InboundStock>> GetInboundStockBySupplierAsync(int supplierId);

        // so RestockManager can compute timelines correctly
        Task<IReadOnlyList<InboundStock>> GetInboundStockByRestockOrderIdAsync(int restockOrderId);
        Task<IReadOnlyList<InboundStock>> GetInboundStockBySupplierAndProductAsync(int supplierId, int productId);
    }
}