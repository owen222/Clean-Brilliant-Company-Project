using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IInboundStockGateway
    {
        Task<int> CreateInboundStock(int restockOrderId, int productId, int supplierId, int quantity, string sourcePostalCode, DateTime expiryDate, DateTime manufacturingDate, DateTime arrivalDate);
        Task<DataSet> GetInboundStockBySupplier(int supplierId);
        Task<DataSet> GetInboundStockByRestockOrderId(int restockOrderId);
        Task<DataSet> GetInboundStockBySupplierAndProduct(int supplierId, int productId);
        Task<DataSet> GetInboundStock();
    }
}
