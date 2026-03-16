namespace CleanBrilliant.Domain.Entity
{
    public class Supplier
    {
        public int SupplierID { get; private set; }
        public string Name { get; private set; } = "";
        public string ContactInfo { get; private set; } = "";
        public string CountryCode { get; private set; } = "";
        public string PostalCode { get; private set; } = "";
        public SupplierCategory Category { get; private set; }

        private Supplier() { }

        public Supplier(int supplierID, string name, string contactInfo, string countryCode, string postalCode, SupplierCategory category)
        {
            SupplierID = supplierID;
            Name = name;
            ContactInfo = contactInfo;
            CountryCode = countryCode;
            PostalCode = postalCode;
            Category = category;
        }

        // Domain behaviours
        public void SetName(string name) => Name = name;
        public void SetContactInfo(string contactInfo) => ContactInfo = contactInfo;
        public void SetCountryCode(string countryCode) => CountryCode = countryCode;
        public void SetPostalCode(string postalCode) => PostalCode = postalCode;
        public void SetCategory(SupplierCategory category) => Category = category;
    }
}
