using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementMetricsCalculator : IInventoryMovementMetrics
    {
        private readonly IInventoryMovementDataQuery _movementDataQuery;

        public MovementMetricsCalculator(IInventoryMovementDataQuery movementDataQuery)
        {
            _movementDataQuery = movementDataQuery;
        }

        public Task<IReadOnlyList<int>> ListStockedProductIds(DateOnly asOf)
        {
            return _movementDataQuery.ListStockedProductIds(asOf);
        }

        public async Task<(int TotalOutboundQty, decimal SalesVelocity, int DaysInStock, int DaysSinceLastOutbound, DateOnly? LastOutboundDate)> ComputeSnapshotMetrics(
            int productId,
            DateOnly start,
            DateOnly end)
        {
            ValidateProductId(productId);
            ValidateDateRange(start, end);

            var inputs = await _movementDataQuery.GetMetricInputs(productId, start, end);
            var inclusiveDayCount = end.DayNumber - start.DayNumber + 1;
            var salesVelocity = inclusiveDayCount <= 0
                ? 0m
                : decimal.Divide(inputs.TotalOutboundQty, inclusiveDayCount);
            var daysInStock = inputs.CurrentStock <= 0 || inputs.OldestReceivedDate is null
                ? 0
                : Math.Max(0, end.DayNumber - inputs.OldestReceivedDate.Value.DayNumber);
            var daysSinceLastOutbound = inputs.LatestOutboundDate is null
                ? daysInStock
                : Math.Max(0, end.DayNumber - inputs.LatestOutboundDate.Value.DayNumber);

            return (
                inputs.TotalOutboundQty,
                salesVelocity,
                daysInStock,
                daysSinceLastOutbound,
                inputs.LatestOutboundDate);
        }

        public async Task<decimal> ComputeSalesVelocity(int productId, DateOnly start, DateOnly end)
        {
            var metrics = await ComputeSnapshotMetrics(productId, start, end);
            return metrics.SalesVelocity;
        }

        public async Task<int> ComputeDaysInStock(int productId, DateOnly asOf)
        {
            var metrics = await ComputeSnapshotMetrics(productId, asOf, asOf);
            return metrics.DaysInStock;
        }

        public async Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf)
        {
            var metrics = await ComputeSnapshotMetrics(productId, asOf, asOf);
            return metrics.DaysSinceLastOutbound;
        }

        public async Task<DateOnly?> GetLastOutboundDate(int productId, DateOnly asOf)
        {
            var metrics = await ComputeSnapshotMetrics(productId, asOf, asOf);
            return metrics.LastOutboundDate;
        }

        private static void ValidateDateRange(DateOnly start, DateOnly end)
        {
            if (end < start)
                throw new ArgumentException("End date cannot be before start date.");
        }

        private static void ValidateProductId(int productId)
        {
            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");
        }
    }
}
