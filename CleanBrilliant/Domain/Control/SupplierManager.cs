using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    public class SupplierManager : ISupplierQuery
    {
        private readonly ISupplierGateway _gateway;

        public SupplierManager(ISupplierGateway gateway)
        {
            _gateway = gateway;
        }

        // + listSuppliers(): List<Supplier>
        public async Task<List<Supplier>> ListSuppliers()
        {
            var list = new List<Supplier>();

            var ds = await _gateway.GetAll();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToSupplier(row));
                }
            }

            return list;
        }

        // + getSupplierByID(supplierID: Int): Supplier?
        public async Task<Supplier?> GetSupplierByID(int supplierID)
        {
            var ds = await _gateway.GetById(supplierID);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return null;

            return MapRowToSupplier(ds.Tables[0].Rows[0]);
        }

        // + searchSupplier(keyword: String): List<Supplier>
        public async Task<List<Supplier>> SearchSupplier(string keyword)
        {
            var list = new List<Supplier>();

            var ds = await _gateway.Search(keyword);
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToSupplier(row));
                }
            }

            return list;
        }

        // + createSupplier(...): Int
        public Task<int> CreateSupplier(string name, string contactInfo, string countryCode, string postalCode, SupplierCategory category)
        {
            return _gateway.Create(name, contactInfo, countryCode, postalCode, category.ToPostgresString());
        }

        // + updateSupplier(...): Boolean
        public async Task<bool> UpdateSupplier(int supplierID, string name, string contactInfo, string countryCode, string postalCode, SupplierCategory category)
        {
            var supplier = await GetSupplierByID(supplierID);
            if (supplier == null)
                throw new InvalidOperationException($"Supplier {supplierID} not found.");

            supplier.UpdateDetails(name, contactInfo, countryCode, postalCode, category);

            return await _gateway.Update(supplierID, supplier.GetName(), supplier.GetContactInfo(), supplier.GetCountryCode(), supplier.GetPostalCode(), supplier.GetCategory().ToPostgresString());
        }

        // + removeSupplier(supplierID: Int): Boolean
        public Task<bool> RemoveSupplier(int supplierID)
        {
            return _gateway.Delete(supplierID);
        }

        // + getCountryCode(supplierID: Int): String?
        public async Task<string?> GetCountryCode(int supplierID)
        {
            var supplier = await GetSupplierByID(supplierID);
            return supplier?.GetCountryCode();
        }

        // + getPostalCode(supplierID: Int): String?
        public async Task<string?> GetPostalCode(int supplierID)
        {
            var supplier = await GetSupplierByID(supplierID);
            return supplier?.GetPostalCode();
        }

        // + supplierExists(supplierID: Int): Boolean
        public Task<bool> SupplierExists(int supplierID)
        {
            return _gateway.Exists(supplierID);
        }

        public Task<bool> SupplierNameExists(string name, int? excludeId = null)
        {
            return _gateway.ExistsByName(name, excludeId);
        }

        public Task<bool> SupplierContactInfoExists(string contactInfo, int? excludeId = null)
        {
            return _gateway.ExistsByContactInfo(contactInfo, excludeId);
        }

        // Helper method to map DataRow to Supplier entity
        private Supplier MapRowToSupplier(DataRow row)
        {
            var categoryString = row["category"].ToString() ?? string.Empty;
            var category = SupplierCategoryExtensions.ParseSupplierCategory(categoryString);

            return new Supplier(
                supplierId: Convert.ToInt32(row["supplier_id"]),
                name: row["name"].ToString() ?? string.Empty,
                contactInfo: row["contact_info"].ToString() ?? string.Empty,
                countryCode: row["country_code"].ToString() ?? string.Empty,
                postalCode: row["postal_code"].ToString() ?? string.Empty,
                category: category
            );
        }
    }
}
