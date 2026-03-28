using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ICategoryQuery
    {
        Task<bool> CategoryExists(int categoryId);
        Task<List<CategoryDTO>> ListAllCategory();
    }
}


