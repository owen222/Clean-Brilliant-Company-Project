using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IStockCommand
{
    Task<bool> CreateStock(int productId, int threshold);
    Task<bool> UpdateThreshold(int productId, int threshold);
    Task<bool> DeleteStock(int productId);
}
}