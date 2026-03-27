using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.Entity
{
    public class Supplier
    {
        // Private attributes
        private int _supplierId;
        private string _name;
        private string _contactInfo;
        private string _countryCode;
        private string _postalCode;
        private SupplierCategory _category;

        private Supplier()
        {
            _name = "";
            _contactInfo = "";
            _countryCode = "";
            _postalCode = "";
        }

        public Supplier(int supplierId, string name, string contactInfo, string countryCode, string postalCode, SupplierCategory category)
        {
            _supplierId = supplierId;
            _name = name;
            _contactInfo = contactInfo;
            _countryCode = countryCode;
            _postalCode = postalCode;
            _category = category;
        }

        // Private setters
        private void _setName(string name) => _name = name;
        private void _setContactInfo(string contactInfo) => _contactInfo = contactInfo;
        private void _setCountryCode(string countryCode) => _countryCode = countryCode;
        private void _setPostalCode(string postalCode) => _postalCode = postalCode;
        private void _setCategory(SupplierCategory category) => _category = category;

        // Public getters
        public int GetSupplierId() => _supplierId;
        public string GetName() => _name;
        public string GetContactInfo() => _contactInfo;
        public string GetCountryCode() => _countryCode;
        public string GetPostalCode() => _postalCode;
        public SupplierCategory GetCategory() => _category;

        // Use-case: UpdateSupplier — mutates the editable fields of a supplier
        public void UpdateDetails(string name, string contactInfo, string countryCode, string postalCode, SupplierCategory category)
        {
            _setName(name);
            _setContactInfo(contactInfo);
            _setCountryCode(countryCode);
            _setPostalCode(postalCode);
            _setCategory(category);
        }
    }
}
