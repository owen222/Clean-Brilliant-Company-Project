using CleanBrilliant.Domain.Entity;
using System.Data;
using Npgsql;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IStockMapper
    {
        // Stock Methods
        Task<DataSet> GetAll();
        Task<DataSet> GetByProductId(int productId);
        Task<bool> Insert(int productId, int lowStockThreshold);
        Task<bool> UpdateThreshold(int productId, int lowStockThreshold);
        Task<bool> Delete(int productId);


        // Batch & Defect Methods
        Task<DataSet> GetBatchesByProductId(int productId);
        Task<int> InsertBatch(int productId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity);
        Task<bool> UpdateBatch(int serialBatchId, int quantity);
        Task<bool> DeleteBatch(int serialBatchId);

        Task<DataSet> GetDefectsByProductId(int productId);
        Task<bool> InsertDefect(int productId, int batchId, decimal repricing);
    }
}