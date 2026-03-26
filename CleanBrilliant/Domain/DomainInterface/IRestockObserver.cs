namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        Task UpdateAsync(int supplierId, int productId, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
