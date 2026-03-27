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

        protected async Task NotifyObserversAsync(int supplierId, int productId, int restockOrderId, int expectedQuantity, int receivedQuantity, DateTime expectedDate, DateTime actualDate)
        {
            await Task.WhenAll(_observers.Select(o => o.UpdateAsync(supplierId, productId, restockOrderId, expectedQuantity, receivedQuantity, expectedDate, actualDate)));
        }
    }
}
