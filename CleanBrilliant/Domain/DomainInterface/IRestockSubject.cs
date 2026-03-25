using CleanBrilliant.Domain.BoundaryInterface;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockSubject
    {
        void RegisterObserver(IRestockObserver o);
        void UnregisterObserver(IRestockObserver o);
        void NotifyObservers(string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
