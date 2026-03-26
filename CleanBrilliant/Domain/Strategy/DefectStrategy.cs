using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Strategy
{
    // Deducts stock from batches that have defect items first, then falls back to FIFO
    public class DefectStrategy : IStockDeductionStrategy
    {
        public List<(int serialBatchId, int quantity)> DeductStock(Stock stock, int quantity, IEnumerable<DefectItem> defects)
        {
            var deductions = new List<(int serialBatchId, int quantity)>();
            int remaining = quantity;

            var defectBatchIds = defects
                .Select(d => d.GetProductBatchID())
                .ToHashSet();

            // Deduct from defective batches first, capped to each batch's defect count
            var defectBatches = stock.GetBatches()
                .Where(b => b.GetQuantity() > 0 && defectBatchIds.Contains(b.GetSerialBatchID()))
                .OrderBy(b => b.GetExpiryDate())
                .ToList();

            foreach (var batch in defectBatches)
            {
                if (remaining <= 0) break;
                int defectCount = batch.GetDefectItems().Count;
                int take = Math.Min(Math.Min(batch.GetQuantity(), defectCount), remaining);
                if (take <= 0) continue;
                deductions.Add((batch.GetSerialBatchID(), take));
                remaining -= take;
            }

            // Fall back to remaining batches by earliest manufacturing date, then earliest expiry date
            if (remaining > 0)
            {
                var deductedIds = deductions.Select(d => d.serialBatchId).ToHashSet();

                var remainingBatches = stock.GetBatches()
                    .Where(b => b.GetQuantity() > 0 && !deductedIds.Contains(b.GetSerialBatchID()))
                    .OrderBy(b => b.GetManufacturingDate())
                    .ThenBy(b => b.GetExpiryDate())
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
