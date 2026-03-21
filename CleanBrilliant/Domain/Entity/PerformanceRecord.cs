using System;

namespace CleanBrilliant.Domain.Entity
{
    public class PerformanceRecord
    {
        public int PerformanceRecordId { get; set; }
        public int SupplierId { get; set; }
        public DateTime TransactionDate { get; set; }
        public float OnTimeScore { get; set; }
        public float AccuracyScore { get; set; }
        public float FinalScore { get; set; }
        public RiskLevel RiskLevel { get; set; }
    }
}
