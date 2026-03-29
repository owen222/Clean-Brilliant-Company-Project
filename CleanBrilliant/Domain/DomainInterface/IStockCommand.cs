using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IStockCommand
    {
        Task<int> RecordInboundRestock(int productId, DateTime manufacturingDate, DateTime expiryDate, int quantity);
        Task<List<ProductBatchDTO>> RequestQuantity(int productId, int quantity);
        Task<bool> ReturnStock(int serialBatchId, int qty, decimal reprice);
        Task ClearExpiredBatches(int productId);
    }
}