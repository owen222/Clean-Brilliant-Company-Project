namespace CleanBrilliant.Models
{
    public class SupplierPerformanceViewModel
    {
        public int SupplierId { get; set; }
        public string Name { get; set; } = "";
        public string ContactInfo { get; set; } = "";
        public string CountryCode { get; set; } = "";
        public string PostalCode { get; set; } = "";
        public string Category { get; set; } = "";
        // Performance fields (nullable)
        public float? OnTimeScore { get; set; }
        public float? AccuracyScore { get; set; }
        public float? FinalScore { get; set; }
        public string? RiskLevel { get; set; }
    }
}