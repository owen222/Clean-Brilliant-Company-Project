using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Strategy
{
    // Deducts stock from batches soonest to expire first (FEFO)
    public class ExpiryFIFOStrategy : IStockDeductionStrategy
    {
        public List<(int serialBatchId, int quantity)> DeductStock(Stock stock, int quantity, IEnumerable<DefectItem> defects)
        {
            var deductions = new List<(int, int)>();
            int remaining = quantity;

            var batches = stock.GetBatches()
                .Where(b => b.GetQuantity() > 0)
                .OrderBy(b => b.GetExpiryDate())
                .ThenBy(b => b.GetReceivedDate())
                .ToList();

            foreach (var batch in batches)
            {
                if (remaining <= 0) break;

                int take = Math.Min(batch.GetQuantity(), remaining);
                deductions.Add((batch.GetSerialBatchID(), take));
                remaining -= take;
            }

            return deductions;
        }
    }
}
