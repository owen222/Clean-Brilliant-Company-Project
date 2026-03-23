using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ITransactionDataGateway
    {
        Task<Transaction?> FindById(int transactionId);
        Task<List<Transaction>> FindByProductAndDate(int productId, DateTime start, DateTime end);
        Task<List<Transaction>> FindByDateRange(DateTime start, DateTime end);
        Task<List<Transaction>> FindByTypeAndStatus(string type, string status);
        Task<int> Insert(Transaction transaction);
        Task Update(Transaction transaction);
        Task Delete(int transactionId);
    }
}