namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IRestockObserver
    {
        void Update(string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
