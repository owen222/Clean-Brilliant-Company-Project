namespace CleanBrilliant.Domain.Entity
{
    public enum SupplierCategory
    {
        LongCreditPartner,
        QuickTurnaroundTime,
        NewUntestedPartner
    }

    public static class SupplierCategoryExtensions
    {
        // Map C# enum to PostgreSQL enum string (e.g. LongCreditPartner → "LONG_CREDIT_PARTNER")
        public static string ToPostgresString(this SupplierCategory category)
        {
            return category switch
            {
                SupplierCategory.LongCreditPartner   => "LONG_CREDIT_PARTNER",
                SupplierCategory.QuickTurnaroundTime => "QUICK_TURNAROUND_TIME",
                SupplierCategory.NewUntestedPartner  => "NEW_UNTESTED_PARTNER",
                _ => throw new ArgumentOutOfRangeException(nameof(category))
            };
        }

        // Map PostgreSQL enum string to C# enum (e.g. "LONG_CREDIT_PARTNER" → LongCreditPartner)
        public static SupplierCategory ParseSupplierCategory(string value)
        {
            return value.ToUpperInvariant() switch
            {
                "LONG_CREDIT_PARTNER"   => SupplierCategory.LongCreditPartner,
                "QUICK_TURNAROUND_TIME" => SupplierCategory.QuickTurnaroundTime,
                "NEW_UNTESTED_PARTNER"  => SupplierCategory.NewUntestedPartner,
                _ => throw new ArgumentException($"Unknown supplier category: {value}")
            };
        }
    }
}
