using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.ValueObject
{
    public sealed class MovementFilter
    {
        public MovementCategory Category { get; init; }
        public decimal MinVelocity { get; init; }
        public decimal MaxVelocity { get; init; } = decimal.MaxValue;
        public DateOnly StartDate { get; init; }
        public DateOnly EndDate { get; init; }
    }
}
