namespace CleanBrilliant.Domain.DomainInterface
{
    public abstract class RestockSubject
    {
        private readonly List<IRestockObserver> _observers = new();

        public void RegisterObserver(IRestockObserver o)
        {
            if (!_observers.Contains(o))
                _observers.Add(o);
        }

        public void UnregisterObserver(IRestockObserver o)
        {
            _observers.Remove(o);
        }

        public async Task NotifyObserversAsync(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate)
        {
            await Task.WhenAll(_observers.Select(o => o.UpdateAsync(supplierId, productId, sourcePostal, qty, expectedDate, actualDate)));
        }
    }
}
