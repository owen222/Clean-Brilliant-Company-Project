using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ISupplierGateway
    {
        Task<DataSet> GetAll();
        Task<DataSet> GetById(int supplierId);
        Task<DataSet> Search(string keyword);

        Task<int> Create(string name, string contactInfo, string countryCode, string postalCode, string category);
        Task<bool> Update(int supplierId, string name, string contactInfo, string countryCode, string postalCode, string category);
        Task<bool> Delete(int supplierId);
        Task<bool> Exists(int supplierId);
        Task<bool> ExistsByName(string name, int? excludeId = null);
        Task<bool> ExistsByContactInfo(string contactInfo, int? excludeId = null);
    }
}
