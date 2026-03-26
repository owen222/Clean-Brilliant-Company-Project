namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        void Update(int supplierId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
