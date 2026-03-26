namespace CleanBrilliant.Domain.DomainInterface
{
    public abstract class RestockSubject
    {
        void RegisterObserver(IRestockObserver o);
        void UnregisterObserver(IRestockObserver o);
        void NotifyObservers(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
