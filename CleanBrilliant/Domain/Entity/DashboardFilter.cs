namespace CleanBrilliant.Domain.Entity
{
    public class DashboardFilter
    {
        public string? MovementCategory { get; set; }
        public int TopN { get; set; } = 5;
    }
}