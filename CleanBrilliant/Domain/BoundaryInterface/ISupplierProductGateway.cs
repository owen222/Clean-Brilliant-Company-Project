using System.Data;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ISupplierProductGateway
    {
        Task<DataSet> GetAll();
        Task<DataSet> GetBySupplier(int supplierID);
        Task<DataSet> GetByProduct(int productID);
        Task<DataSet> GetById(int supplierProductID);

        Task<int> Create(int supplierID, int productID, int leadTimeDays, decimal unitCost);
        Task<bool> Update(int supplierProductID, int leadTimeDays, decimal unitCost);
        Task<bool> Delete(int supplierProductID);
        Task<bool> Exists(int supplierProductID);
        Task<bool> ExistsBySupplierAndProduct(int supplierID, int productID);
    }
}
