namespace CleanBrilliant.Domain.DomainInterface
{
    public interface ISupplierScoreSubject
    {
        void Attach(ISupplierScoreObserver observer);
        void Detach(ISupplierScoreObserver observer);
        void NotifyObservers();
    }
}