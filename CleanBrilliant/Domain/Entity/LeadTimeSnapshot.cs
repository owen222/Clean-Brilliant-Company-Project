namespace CleanBrilliant.Domain.Entity
{
    public class LeadTimeSnapshot
    {
        public int SnapshotId { get; private set; }
        public int ProductId { get; private set; }
        public int AverageLeadTimeDays { get; private set; }
        public DateTime CapturedAt { get; private set; }

        private LeadTimeSnapshot() { }

        public LeadTimeSnapshot(int productId, int averageLeadTimeDays)
        {
            ProductId = productId;
            AverageLeadTimeDays = averageLeadTimeDays;
            CapturedAt = DateTime.UtcNow;
        }
    }
}