using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IStockDeductionStrategy
    {
        List<(int serialBatchId, int quantity)> DeductStock(Stock stock, int quantity, IEnumerable<DefectItem> defects);
    }
}
