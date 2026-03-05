using CleanBrilliant.Domain.Entity;
using Npgsql;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IStockMapper
    {
        Task<NpgsqlDataReader> GetAll();

        Task<NpgsqlDataReader> GetByProductId(int productId);

        Task<bool> Insert(int productId, int lowStockThreshold);

        Task<bool> UpdateThreshold(int productId, int lowStockThreshold);

        Task<bool> Delete(int productId);
    }
}