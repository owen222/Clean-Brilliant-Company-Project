using CleanBrilliant.Domain.Entity;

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

        // Required by EF Core
        public PerformanceRecord() { }

        public PerformanceRecord(
            int performanceRecordId,
            int supplierId,
            DateTime transactionDate,
            float onTimeScore,
            float accuracyScore,
            float finalScore,
            RiskLevel riskLevel)
        {
            PerformanceRecordId = performanceRecordId;
            SupplierId = supplierId;
            TransactionDate = transactionDate;
            OnTimeScore = onTimeScore;
            AccuracyScore = accuracyScore;
            FinalScore = finalScore;
            RiskLevel = riskLevel;
        }

        public string GetPerformanceRecordDetails()
        {
            return $"{SupplierId} - On Time: {OnTimeScore}, Accuracy: {AccuracyScore}, Final Score: {FinalScore}";
        }
    }
}