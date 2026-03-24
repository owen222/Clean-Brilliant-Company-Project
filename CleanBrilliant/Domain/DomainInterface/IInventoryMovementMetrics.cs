namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IInventoryMovementMetrics
    {
        Task<IReadOnlyList<int>> ListStockedProductIds(DateOnly asOf);
        Task<decimal> ComputeSalesVelocity(int productId, DateOnly start, DateOnly end);
        Task<int> ComputeDaysInStock(int productId, DateOnly asOf);
        Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf);
    }
}
