namespace CleanBrilliant.Domain.ValueObject
{
    public sealed record DateRange(DateOnly StartDate, DateOnly EndDate)
    {
        public int InclusiveDayCount
        {
            get
            {
                if (EndDate < StartDate)
                    throw new ArgumentException("EndDate cannot be before StartDate.");

                return EndDate.DayNumber - StartDate.DayNumber + 1;
            }
        }
    }
}
