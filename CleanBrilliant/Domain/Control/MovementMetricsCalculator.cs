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

        public async Task<decimal> ComputeSalesVelocity(int productId, DateOnly start, DateOnly end)
        {
            ValidateProductId(productId);
            ValidateDateRange(start, end);

            var inputs = await _movementDataQuery.GetMetricInputs(productId, start, end);
            var inclusiveDayCount = end.DayNumber - start.DayNumber + 1;
            return inclusiveDayCount <= 0
                ? 0m
                : decimal.Divide(inputs.TotalOutboundQty, inclusiveDayCount);
        }

        public async Task<int> ComputeDaysInStock(int productId, DateOnly asOf)
        {
            ValidateProductId(productId);

            var inputs = await _movementDataQuery.GetMetricInputs(productId, asOf, asOf);
            if (inputs.CurrentStock <= 0 || inputs.OldestReceivedDate is null)
                return 0;

            return Math.Max(0, asOf.DayNumber - inputs.OldestReceivedDate.Value.DayNumber);
        }

        public async Task<int> DaysSinceLastOutbound(int productId, DateOnly asOf)
        {
            ValidateProductId(productId);

            var inputs = await _movementDataQuery.GetMetricInputs(productId, asOf, asOf);
            if (inputs.LatestOutboundDate is null)
            {
                if (inputs.CurrentStock <= 0 || inputs.OldestReceivedDate is null)
                    return 0;

                return Math.Max(0, asOf.DayNumber - inputs.OldestReceivedDate.Value.DayNumber);
            }

            return Math.Max(0, asOf.DayNumber - inputs.LatestOutboundDate.Value.DayNumber);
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
