namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IInventoryMovementMetrics
    {
        Task<IReadOnlyList<int>> ListStockedProductIds(DateOnly asOf);
        Task<(int TotalOutboundQty, decimal SalesVelocity, int DaysInStock, int DaysSinceLastOutbound, DateOnly? LastOutboundDate)> ComputeSnapshotMetrics(int productId, DateOnly start, DateOnly end);
        Task<decimal> ComputeSalesVelocity(int productId, DateOnly start, DateOnly end);
        Task<int> ComputeDaysInStock(int productId, DateOnly asOf);
        Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf);
        Task<DateOnly?> GetLastOutboundDate(int productId, DateOnly asOf);
    }
}
