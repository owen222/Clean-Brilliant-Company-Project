using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Strategy
{
    // Deducts stock from batches with earliest manufacturing date first, then earliest expiry date as tiebreaker
    public class ExpiryFIFOStrategy : IStockDeductionStrategy
    {
        public List<(int serialBatchId, int quantity)> DeductStock(Stock stock, int quantity, IEnumerable<DefectItem> defects)
        {
            var deductions = new List<(int, int)>();
            int remaining = quantity;

            var batches = stock.GetBatches()
                .Where(b => b.GetQuantity() > 0 && b.GetExpiryDate() > DateTime.UtcNow)
                .OrderBy(b => b.GetManufacturingDate())
                .ThenBy(b => b.GetExpiryDate())
                .ToList();

            foreach (var batch in batches)
            {
                if (remaining <= 0) break;

                int defectCount = batch.GetDefectItems().Count;
                int available = batch.GetQuantity() - defectCount;
                if (available <= 0) continue;

                int take = Math.Min(available, remaining);
                deductions.Add((batch.GetSerialBatchID(), take));
                remaining -= take;
            }

            return deductions;
        }
    }
}
