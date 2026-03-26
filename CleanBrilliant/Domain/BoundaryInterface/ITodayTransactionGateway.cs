using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ITodayTransactionGateway
    {
        Task<DataSet> GetToday();
        Task<DataSet> GetTodayById(int transactionId);
        Task<int> Create(int productId, int? productBatchId, int quantityChange, int totalQuantityAfterChange, string transactionType);
        Task<bool> Update(int transactionId, int productId, int? productBatchId, int quantityChange, int totalQuantityAfterChange, string transactionType);
        Task<bool> Delete(int transactionId);
    }
}