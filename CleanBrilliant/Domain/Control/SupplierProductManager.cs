using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    public class SupplierProductManager : ISupplierProductQuery
    {
        private readonly ISupplierProductGateway _gateway;
        private readonly ISupplierQuery _supplierQuery;
        private readonly IProductGateway _productGateway;

        public SupplierProductManager(ISupplierProductGateway gateway, ISupplierQuery supplierQuery, IProductGateway productGateway)
        {
            _gateway = gateway;
            _supplierQuery = supplierQuery;
            _productGateway = productGateway;
        }

        // + doesSupplierProductMappingExist(supplierID: Int, productID: Int): Boolean
        public Task<bool> DoesSupplierProductMappingExist(int supplierID, int productID)
        {
            return _gateway.ExistsBySupplierAndProduct(supplierID, productID);
        }


        // + createSupplierProduct(...): Int
        public async Task<int> CreateSupplierProduct(int supplierID, int productID, int leadTimeDays, decimal unitCost)
        {
            if (!await _supplierQuery.SupplierExists(supplierID))
                throw new ArgumentException("Supplier not found");

            if (!await _productGateway.Exists(productID))
                throw new ArgumentException("Product not found");

            if (await _gateway.ExistsBySupplierAndProduct(supplierID, productID))
                throw new ArgumentException($"A mapping for supplier {supplierID} and product {productID} already exists.");

            return await _gateway.Create(supplierID, productID, leadTimeDays, unitCost);
        }

        // + updateSupplierProduct(...): Boolean
        public async Task<bool> UpdateSupplierProduct(int supplierProductID, int leadTimeDays, decimal unitCost)
        {
            var supplierProduct = await GetSupplierProductDetail(supplierProductID);
            if (supplierProduct == null)
                throw new InvalidOperationException($"Supplier product {supplierProductID} not found.");

            supplierProduct.UpdateDetails(leadTimeDays, unitCost);

            return await _gateway.Update(supplierProductID, supplierProduct.GetLeadTimeDays(), supplierProduct.GetUnitCost());
        }

        // + removeSupplierProduct(supplierProductID: Int): Boolean
        public Task<bool> RemoveSupplierProduct(int supplierProductID)
        {
            return _gateway.Delete(supplierProductID);
        }

        // + listSupplierProductsBySupplier(supplierID: Int): List<SupplierProduct>
        public async Task<List<SupplierProduct>> ListSupplierProductsBySupplier(int supplierID)
        {
            var list = new List<SupplierProduct>();

            var ds = await _gateway.GetBySupplier(supplierID);
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToSupplierProduct(row));
                }
            }

            return list;
        }

        // + getSupplierProductDetail(supplierProductID: Int): SupplierProduct?
        public async Task<SupplierProduct?> GetSupplierProductDetail(int supplierProductID)
        {
            var ds = await _gateway.GetById(supplierProductID);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return null;

            return MapRowToSupplierProduct(ds.Tables[0].Rows[0]);
        }

        // + listSupplierProducts(): List<SupplierProductDTO>
        public async Task<List<SupplierProductDTO>> ListSupplierProducts()
        {
            var list = new List<SupplierProductDTO>();

            var ds = await _gateway.GetAll();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToDTO(row));
                }
            }

            return list;
        }

        // + listSupplierIDsForProduct(productID: Int): List<Int>
        public async Task<List<int>> ListSupplierIDsForProduct(int productID)
        {
            var list = new List<int>();

            var ds = await _gateway.GetByProduct(productID);
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(Convert.ToInt32(row["supplier_id"]));
                }
            }

            return list;
        }

        // + getAverageLeadTime(productID: Int): Int
        public async Task<int> GetAverageLeadTime(int productID)
        {
            var ds = await _gateway.GetByProduct(productID);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return 0;

            var total = 0;
            var count = ds.Tables[0].Rows.Count;
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                total += Convert.ToInt32(row["lead_time_days"]);
            }

            return (total + count - 1) / count;
        }

        // + hasSingleSource(productID: Int): Boolean
        public async Task<bool> HasSingleSource(int productID)
        {
            var ds = await _gateway.GetByProduct(productID);

            if (ds.Tables.Count == 0)
                return false;

            return ds.Tables[0].Rows.Count == 1;
        }

        // Helper method to map DataRow to SupplierProduct entity
        private SupplierProduct MapRowToSupplierProduct(DataRow row)
        {
            return new SupplierProduct(
                supplierProductId: Convert.ToInt32(row["supplier_product_id"]),
                supplierId: Convert.ToInt32(row["supplier_id"]),
                productId: Convert.ToInt32(row["product_id"]),
                leadTimeDays: Convert.ToInt32(row["lead_time_days"]),
                unitCost: Convert.ToDecimal(row["unit_cost"])
            );
        }

        // Helper method to map DataRow to SupplierProductDTO
        private SupplierProductDTO MapRowToDTO(DataRow row)
        {
            return new SupplierProductDTO(
                supplierProductID: Convert.ToInt32(row["supplier_product_id"]),
                supplierID: Convert.ToInt32(row["supplier_id"]),
                productID: Convert.ToInt32(row["product_id"]),
                leadTimeDays: Convert.ToInt32(row["lead_time_days"]),
                unitCost: Convert.ToDecimal(row["unit_cost"])
            );
        }
    }
}
