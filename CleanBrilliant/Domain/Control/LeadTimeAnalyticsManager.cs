using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.BoundaryInterface;

namespace CleanBrilliant.Domain.Control
{
    public class LeadTimeAnalyticsManager : ILeadTimeAnalyticsService
    {
        // TODO: Implement ProductGateway for IProductQuery
        // private readonly IProductQuery _productQuery;
        // private readonly ISupplierProductQuery _supplierProductQuery;
        private readonly ILeadTimeSnapshotMapper _snapshotMapper;

        public LeadTimeAnalyticsManager(
            // IProductQuery productQuery,
            // ISupplierProductQuery supplierProductQuery,
            ILeadTimeSnapshotMapper snapshotMapper)
        {
            // _productQuery = productQuery;
            // _supplierProductQuery = supplierProductQuery;
            _snapshotMapper = snapshotMapper;
        }

        // ILeadTimeAnalyticsService implementation
        public async Task<int> CalculateAverageLeadTimeAsync(int productId, int days)
        {
            var snapshots = await _snapshotMapper.FindByProductAsync(productId);
            var recent = snapshots.Where(s => s.CapturedAt >= DateTime.UtcNow.AddDays(-days)).ToList();
            if (!recent.Any())
                return 0;

            return (int)Math.Round(recent.Average(s => s.AverageLeadTimeDays));
        }

        // // Additional methods
        // public async Task CaptureCurrentLeadTimesAsync()
        // {
        //     var productIds = await _productQuery.GetAllProductIdsAsync();
        //     foreach (var productId in productIds)
        //     {
        //         var avgLeadTime = await _supplierProductQuery.GetAverageLeadTimeAsync(productId);
        //         var snapshot = new LeadTimeSnapshot(productId, avgLeadTime);
        //         await _snapshotMapper.InsertAsync(snapshot);
        //     }
        // }

        public async Task<List<LeadTimeSnapshot>> GetLeadTimeHistoryAsync(int productId)
        {
            return await _snapshotMapper.FindByProductAsync(productId);
        }

        public async Task<int> CalculateLeadTimeStdDevAsync(int productId, int days)
        {
            var snapshots = await _snapshotMapper.FindByProductAsync(productId);
            var recent = snapshots.Where(s => s.CapturedAt >= DateTime.UtcNow.AddDays(-days)).ToList();
            if (recent.Count < 2)
                return 0;

            var avg = recent.Average(s => s.AverageLeadTimeDays);
            var sumSquares = recent.Sum(s => Math.Pow(s.AverageLeadTimeDays - avg, 2));
            var stdDev = Math.Sqrt(sumSquares / (recent.Count - 1));
            return (int)Math.Round(stdDev);
        }
    }
}