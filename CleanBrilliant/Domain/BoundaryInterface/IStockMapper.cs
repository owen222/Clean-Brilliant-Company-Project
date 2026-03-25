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


        // Batch Methods
        Task<DataSet> GetAllBatches();
        Task<DataSet> GetBatchesByProductId(int productId);
        Task<DataSet> GetBatchById(int serialBatchId);
        Task<int> InsertBatch(int productId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity);
        Task<bool> UpdateBatch(int productId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity);
        Task<bool> DeleteBatch(int serialBatchId);


        // Defect Methods
        Task<DataSet> GetAllDefects();
        Task<DataSet> GetDefectsByProductId(int productId);
        Task<bool> InsertDefect(int productId, int batchId, decimal repricing);
        Task DeleteDefectsByBatchId(int serialBatchId);
        Task DeleteDefectsByBatchIdWithLimit(int serialBatchId, int count);
    }
}