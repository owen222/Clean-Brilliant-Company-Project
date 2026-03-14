using CleanBrilliant.Domain.Entity;
using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IInboundStockGateway
    {
        Task<int> CreateInboundStock(InboundStock inbound);
        Task<DataSet> GetInboundStockBySupplier(int supplierId);
        Task<DataSet> GetInboundStockByRestockOrderId(int restockOrderId);
        Task<DataSet> GetInboundStockBySupplierAndProduct(int supplierId, int productId);
        Task<DataSet> GetInboundStock();
    }
}
