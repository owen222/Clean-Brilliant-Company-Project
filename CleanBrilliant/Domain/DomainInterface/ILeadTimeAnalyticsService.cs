namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ILeadTimeAnalyticsService
    {
        Task<int> CalculateAverageLeadTimeAsync(int productId, int days);
    }
}