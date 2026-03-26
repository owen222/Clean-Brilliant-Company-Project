namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockObserver
    {
        Task UpdateAsync(string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate);
    }
}
