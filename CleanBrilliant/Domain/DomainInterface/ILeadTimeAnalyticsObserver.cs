namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ILeadTimeAnalyticsObserver : IRestockObserver
    {
        Task RecordLeadTimeSnapshotAsync(int productId, DateOnly expectedDeliveryDate, DateOnly actualDeliveryDate);
    }
}
