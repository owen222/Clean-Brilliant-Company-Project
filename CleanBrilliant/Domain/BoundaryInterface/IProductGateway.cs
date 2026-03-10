using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IProductGateway
    {
        Task<DataSet> GetAll();
        Task<DataSet> GetById(int productId);
        Task<DataSet> GetByCategory(int categoryId);
        Task<DataSet> Search(string keyword);

        Task<int> Create(string name, string description, int categoryId, decimal volume, 
                         int weight, string ingredients, decimal unitCost, decimal sellPrice);
        Task<bool> Update(int productId, string name, string description, int categoryId, 
                          decimal volume, int weight, string ingredients, decimal unitCost, decimal sellPrice);
        // Task<bool> UpdateToxicPercentage(int productId, float toxicPercentage);
        Task<bool> Delete(int productId);
        Task<bool> Exists(int productId);
    }
}
