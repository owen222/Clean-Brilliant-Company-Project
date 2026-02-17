using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.Control
{
    public class CategoryManager
    {
        private readonly ICategoryGateway _gateway;

        public CategoryManager(ICategoryGateway gateway)
        {
            _gateway = gateway;
        }

        // + createCategory(name: String, description: String): Int
        public Task<int> CreateCategory(string name, string description)
        {
            // default: active on create
            return _gateway.Create(name, description, activityStatus: true);
        }

        // + updateCategoryName(categoryId: Int, newName: String): Boolean
        public Task<bool> UpdateCategoryName(int categoryId, string newName)
        {
            return _gateway.UpdateName(categoryId, newName);
        }

        // + updateCategoryDescription(categoryId: Int, newDescription: String): Boolean
        public Task<bool> UpdateCategoryDescription(int categoryId, string newDescription)
        {
            return _gateway.UpdateDescription(categoryId, newDescription);
        }

        // + activateCategory(categoryId: Int): Boolean
        public Task<bool> ActivateCategory(int categoryId)
        {
            return _gateway.UpdateActivityStatus(categoryId, status: true);
        }

        // + deactivateCategory(categoryId: Int): Boolean
        public Task<bool> DeactivateCategory(int categoryId)
        {
            return _gateway.UpdateActivityStatus(categoryId, status: false);
        }

        // + deleteCategory(categoryId: Int): Boolean
        public Task<bool> DeleteCategory(int categoryId)
        {
            return _gateway.Delete(categoryId);
        }

        // + getCategoryById(categoryId: Int): Category
        public async Task<Category> GetCategoryById(int categoryId)
        {
            await using var reader = await _gateway.GetById(categoryId);

            if (!await reader.ReadAsync())
                throw new KeyNotFoundException($"Category not found: {categoryId}");

            var id = reader.GetInt32(reader.GetOrdinal("category_id"));
            var name = reader.GetString(reader.GetOrdinal("name"));
            var description = reader.GetString(reader.GetOrdinal("description"));
            var status = reader.GetBoolean(reader.GetOrdinal("activity_status"));

            return new Category(id, name, description, status);
        }

        // + categoryExists(categoryId: Int): Boolean
        public async Task<bool> CategoryExists(int categoryId)
        {
            await using var reader = await _gateway.GetById(categoryId);
            return await reader.ReadAsync();
        }

        // + listAllCategory(): List<CategoryDTO>
        public async Task<List<CategoryDTO>> ListAllCategory()
        {
            var list = new List<CategoryDTO>();

            await using var reader = await _gateway.GetAll();
            while (await reader.ReadAsync())
            {
                list.Add(new CategoryDTO
                {
                    Id = reader.GetInt32(reader.GetOrdinal("category_id")),
                    Name = reader.GetString(reader.GetOrdinal("name")),
                    Description = reader.GetString(reader.GetOrdinal("description")),
                    ActivityStatus = reader.GetBoolean(reader.GetOrdinal("activity_status"))
                });
            }

            return list;
        }
    }
}
