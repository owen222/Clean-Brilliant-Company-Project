namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ISupplierScoreSubject
    {
        void Attach(ISupplierScoreObserver observer);
        void Detach(ISupplierScoreObserver observer);
        void NotifyObservers();
    }
}