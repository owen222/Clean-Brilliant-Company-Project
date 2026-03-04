using CleanBrilliant.Domain.Entity;
using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IProductGateway
    {
        Task<DataSet> GetAll();
        Task<DataSet> GetById(int productId);
        Task<DataSet> GetByCategory(int categoryId);
        Task<DataSet> Search(string keyword);

        Task<int> Create(Product product);
        Task<bool> Update(Product product);
        // Task<bool> UpdateToxicPercentage(int productId, float toxicPercentage);
        Task<bool> Delete(int productId);
        Task<bool> Exists(int productId);
    }
}
