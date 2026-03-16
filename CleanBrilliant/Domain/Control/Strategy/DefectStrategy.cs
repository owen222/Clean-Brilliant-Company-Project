using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Control.Strategy
{
    // Deducts stock from batches that have defect items first, then falls back to FIFO
    public class DefectStrategy : IStockDeductionStrategy
    {
        public List<(int serialBatchId, int quantity)> DeductStock(Stock stock, DeductionContext context)
        {
            var deductions = new List<(int serialBatchId, int quantity)>();
            int remaining = context.Quantity;

            var defectBatchIds = stock.DefectItems
                .Select(d => d.GetProductBatchID())
                .ToHashSet();

            // Deduct from defective batches first
            var defectBatches = stock.GetBatches()
                .Where(b => b.GetQuantity() > 0 && defectBatchIds.Contains(b.GetSerialBatchID()))
                .OrderBy(b => b.GetExpiryDate())
                .ToList();

            foreach (var batch in defectBatches)
            {
                if (remaining <= 0) break;
                int take = Math.Min(batch.GetQuantity(), remaining);
                deductions.Add((batch.GetSerialBatchID(), take));
                remaining -= take;
            }

            // Fall back to remaining batches by expiry FIFO
            if (remaining > 0)
            {
                var deductedIds = deductions.Select(d => d.serialBatchId).ToHashSet();

                var remainingBatches = stock.GetBatches()
                    .Where(b => b.GetQuantity() > 0 && !deductedIds.Contains(b.GetSerialBatchID()))
                    .OrderBy(b => b.GetExpiryDate())
                    .ThenBy(b => b.GetReceivedDate())
                    .ToList();

                foreach (var batch in remainingBatches)
                {
                    if (remaining <= 0) break;
                    int take = Math.Min(batch.GetQuantity(), remaining);
                    deductions.Add((batch.GetSerialBatchID(), take));
                    remaining -= take;
                }
            }

            return deductions;
        }
    }
}
