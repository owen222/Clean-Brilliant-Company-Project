using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ISupplierProductQuery
    {
        Task<bool> DoesSupplierProductMappingExist(int supplierID, int productID);
        Task<List<int>> ListSupplierIDsForProduct(int productID);
        Task<int> GetAverageLeadTime(int productID);
        Task<bool> HasSingleSource(int productID);
    }
}
