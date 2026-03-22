using CleanBrilliant.DTO;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ITransaction
    {
        Task<int> CreateTransactionRequest(int requestedBy, string type, Dictionary<string, string> parameters);
        Task<string> ExportReport(int transactionId, string format);
        Task<List<ReportResult>> ListReports(string filterType);
        Task<ReportResult?> ReadReport(int transactionId);

        Task CreateTransaction(int productId, int qtyChange, int totalQtyAfterChange, string type, int? productBatchId = null);
        Task<List<Transaction>> ListAllTransactions();
        Task<List<Transaction>> ListTransactionsByProduct(int productId);

        Task<string> ExportDailyReport(string filterType, string format);
    }
}