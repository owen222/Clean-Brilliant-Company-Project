namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        void Update(string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
