namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IInventoryMovementDataQuery
    {
        Task<IReadOnlyList<int>> ListStockedProductIds(DateOnly asOf);
        Task<(int TotalOutboundQty, int CurrentStock, DateOnly? OldestReceivedDate, DateOnly? LatestOutboundDate)> GetMetricInputs(
            int productId,
            DateOnly startDate,
            DateOnly endDate);
    }
}
