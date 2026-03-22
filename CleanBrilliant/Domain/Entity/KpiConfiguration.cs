namespace CleanBrilliant.Domain.Entity
{
    public class KpiConfiguration
    {
        // Properties (Fields)
        public int ConfigId { get; set; } // Primary key, Auto-generated in the database
        public string KpiName { get; set; } = string.Empty; // KPI Name, e.g. "Total Transactions"
        public string DataSource { get; set; } = string.Empty; // The source of data for KPI, e.g. "Inventory"
        public string CalculationFormula { get; set; } = string.Empty; // Formula for calculating the KPI
        public string RefreshFrequency { get; set; } = string.Empty; // How often the KPI refreshes, e.g. "Daily"
        public decimal ThresholdWarning { get; set; } // Threshold value to trigger warnings
        public bool IsActive { get; set; } // Whether the KPI is active
        public int DashboardPosition { get; set; } // The position of this KPI on the dashboard

        // Methods (Optional: Methods for setting and getting properties)
        public KpiConfiguration() { }

        // Constructor
        public KpiConfiguration(int configId, string kpiName, string dataSource, string calculationFormula,
                                string refreshFrequency, decimal thresholdWarning, bool isActive, int dashboardPosition)
        {
            ConfigId = configId;
            KpiName = kpiName;
            DataSource = dataSource;
            CalculationFormula = calculationFormula;
            RefreshFrequency = refreshFrequency;
            ThresholdWarning = thresholdWarning;
            IsActive = isActive;
            DashboardPosition = dashboardPosition;
        }

        // Example Method for displaying the full KPI details
        public string GetKpiDetails()
        {
            return $"{KpiName}: {CalculationFormula} (Threshold: {ThresholdWarning}) - Position: {DashboardPosition}";
        }
    }
}