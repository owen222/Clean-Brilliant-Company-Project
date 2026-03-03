using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ICategoryGateway
    {
        Task<DataSet> GetAll();
        Task<DataSet> GetById(int categoryId);

        Task<int> Create(string name, string description, bool activityStatus);
        Task<bool> UpdateCategory(int categoryId, string? newName, string? newDescription);
        Task<bool> UpdateActivityStatus(int categoryId, bool status);
        Task<bool> Delete(int categoryId);
    }
}
