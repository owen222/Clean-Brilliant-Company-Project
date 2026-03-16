using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ISupplierProductQuery
    {
        Task<List<SupplierProductDTO>> ListSupplierProducts();
        Task<List<int>> ListSupplierIDsForProduct(int productID);
        Task<int> GetAverageLeadTime(int productID);
        Task<bool> HasSingleSource(int productID);
    }
}
