using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Strategy;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IStockDeductionStrategy
    {
        List<(int serialBatchId, int quantity)> DeductStock(Stock stock, DeductionContext context);
    }
}
