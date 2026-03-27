namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        Task UpdateAsync(int supplierId, int productId, int restockOrderId, int expectedQuantity, int receivedQuantity, DateTime expectedDate, DateTime actualDate);
    }
}
