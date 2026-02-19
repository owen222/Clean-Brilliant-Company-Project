using CleanBrilliant.Domain.Entity;
using Npgsql;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ICategoryGateway
    {
        Task<NpgsqlDataReader> GetAll();
        Task<NpgsqlDataReader> GetById(int categoryId);

        Task<int> Create(string name, string description, bool activityStatus);
        Task<bool> UpdateName(int categoryId, string newName);
        Task<bool> UpdateDescription(int categoryId, string newDescription);
        Task<bool> UpdateActivityStatus(int categoryId, bool status);
        Task<bool> Delete(int categoryId);
    }
}
