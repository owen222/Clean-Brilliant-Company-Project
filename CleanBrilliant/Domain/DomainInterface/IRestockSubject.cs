namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockSubject
    {
        void RegisterObserver(IRestockObserver o);
        void UnregisterObserver(IRestockObserver o);
        void NotifyObservers(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
