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

        // Private getters
        private int _getSupplierId() => _supplierId;
        private string _getName() => _name;
        private string _getContactInfo() => _contactInfo;
        private string _getCountryCode() => _countryCode;
        private string _getPostalCode() => _postalCode;
        private SupplierCategory _getCategory() => _category;

        // Private setters
        private void _setName(string name) => _name = name;
        private void _setContactInfo(string contactInfo) => _contactInfo = contactInfo;
        private void _setCountryCode(string countryCode) => _countryCode = countryCode;
        private void _setPostalCode(string postalCode) => _postalCode = postalCode;
        private void _setCategory(SupplierCategory category) => _category = category;

        // Public methods to access getters
        public int GetSupplierId() => _getSupplierId();
        public string GetName() => _getName();
        public string GetContactInfo() => _getContactInfo();
        public string GetCountryCode() => _getCountryCode();
        public string GetPostalCode() => _getPostalCode();
        public SupplierCategory GetCategory() => _getCategory();

        // Public methods to access setters
        public void SetName(string name) => _setName(name);
        public void SetContactInfo(string contactInfo) => _setContactInfo(contactInfo);
        public void SetCountryCode(string countryCode) => _setCountryCode(countryCode);
        public void SetPostalCode(string postalCode) => _setPostalCode(postalCode);
        public void SetCategory(SupplierCategory category) => _setCategory(category);
    }
}
