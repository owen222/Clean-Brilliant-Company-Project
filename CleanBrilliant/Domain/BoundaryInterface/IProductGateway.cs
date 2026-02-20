using CleanBrilliant.Domain.Entity;
using Npgsql;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IProductGateway
    {
        Task<NpgsqlDataReader> GetAll();
        Task<NpgsqlDataReader> GetById(int productId);
        Task<NpgsqlDataReader> GetByCategory(int categoryId);
        Task<NpgsqlDataReader> Search(string keyword);

        Task<int> Create(Product product);
        Task<bool> Update(Product product);
        // Task<bool> UpdateToxicPercentage(int productId, float toxicPercentage);
        Task<bool> Delete(int productId);
        Task<bool> Exists(int productId);
    }
}
