using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using System.Data;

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
            return _gateway.UpdateCategory(categoryId, newName, null);
        }

        // + updateCategoryDescription(categoryId: Int, newDescription: String): Boolean
        public Task<bool> UpdateCategoryDescription(int categoryId, string newDescription)
        {
            return _gateway.UpdateCategory(categoryId, null, newDescription);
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
            var ds = await _gateway.GetById(categoryId);

            var table = ds.Tables["category"];
            if (table == null || table.Rows.Count == 0)
                throw new KeyNotFoundException($"Category not found: {categoryId}");

            var row = table.Rows[0];

            return new Category(
                (int)row["category_id"],
                (string)row["name"],
                row["description"] == DBNull.Value ? "" : (string)row["description"],
                (bool)row["activity_status"]
            );
        }

        // + categoryExists(categoryId: Int): Boolean
        public async Task<bool> CategoryExists(int categoryId)
        {
            var ds = await _gateway.GetById(categoryId);
            var table = ds.Tables["category"];
            if (table == null || table.Rows.Count == 0)
                return false;

            return true;
        }

        // + listAllCategory(): List<CategoryDTO>
        public async Task<List<CategoryDTO>> ListAllCategory()
        {
            var ds = await _gateway.GetAll();

            var table = ds.Tables["category"];

            if (table == null || table.Rows.Count == 0)
                return new List<CategoryDTO>();

            var list = new List<CategoryDTO>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                list.Add(new CategoryDTO
                {
                    Id = (int)row["category_id"],
                    Name = (string)row["name"],
                    Description = row["description"] == DBNull.Value ? "" : (string)row["description"],
                    ActivityStatus = (bool)row["activity_status"]
                });
            }

            return list;
        }
    }
}
