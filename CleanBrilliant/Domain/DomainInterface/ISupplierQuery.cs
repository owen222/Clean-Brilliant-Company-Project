using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ISupplierQuery
    {
        Task<List<Supplier>> ListSuppliers();
        Task<Supplier?> GetSupplierByID(int supplierID);
        Task<string?> GetCountryCode(int supplierID);
        Task<string?> GetPostalCode(int supplierID);
        Task<bool> SupplierExists(int supplierID);
    }
}
