namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        void Update(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
