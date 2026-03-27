using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.BoundaryInterface;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Domain.Control
{
    public class LeadTimeAnalyticsManager : ILeadTimeAnalyticsService, IRestockObserver
    {
        private readonly IProductQuery _productQuery;
        private readonly ISupplierProductQuery _supplierProductQuery;
        private readonly ILeadTimeSnapshotMapper _snapshotMapper;

        public LeadTimeAnalyticsManager(
            IProductQuery productQuery,
            ISupplierProductQuery supplierProductQuery,
            ILeadTimeSnapshotMapper snapshotMapper)
        {
            _productQuery = productQuery;
            _supplierProductQuery = supplierProductQuery;
            _snapshotMapper = snapshotMapper;
        }

        public async Task UpdateAsync(int supplierId, int productId, int restockOrderId, int expectedQuantity, int receivedQuantity, DateTime expectedDate, DateTime actualDate)
        {
            if (productId <= 0 || expectedDate == default || actualDate == default)
            {
                return;
            }

            var expectedDateOnly = DateOnly.FromDateTime(expectedDate);
            var actualDateOnly = DateOnly.FromDateTime(actualDate);
            await RecordLeadTimeSnapshotAsync(productId, expectedDateOnly, actualDateOnly);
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

        public async Task RecordLeadTimeSnapshotAsync(int productId, DateOnly expectedDeliveryDate, DateOnly actualDeliveryDate)
        {
            var leadTimeDays = CalculateLeadTimeDays(expectedDeliveryDate, actualDeliveryDate);
            var snapshot = new LeadTimeSnapshot(productId, leadTimeDays);
            await _snapshotMapper.InsertAsync(snapshot);
        }

        // Additional methods
        public async Task CaptureCurrentLeadTimesAsync()
        {
            var products = await _productQuery.ListProductCatalog();
            var productIds = products.Select(p => p.Id).Distinct().ToList();
            foreach (var productId in productIds)
            {
                var avgLeadTime = await _supplierProductQuery.GetAverageLeadTime(productId);
                var snapshot = new LeadTimeSnapshot(productId, avgLeadTime);
                await _snapshotMapper.InsertAsync(snapshot);
            }
        }

        public async Task<List<LeadTimeSnapshot>> GetLeadTimeHistoryAsync(int productId)
        {
            var snapshots = await _snapshotMapper.FindByProductAsync(productId);
            return snapshots.OrderByDescending(s => s.CapturedAt).ToList();
        }

        public async Task<LeadTimeSupplierInsight> GetSupplierInsightAsync(int productId)
        {
            var supplierIds = await _supplierProductQuery.ListSupplierIDsForProduct(productId);
            var averageLeadTimeDays = await _supplierProductQuery.GetAverageLeadTime(productId);
            var hasSingleSource = await _supplierProductQuery.HasSingleSource(productId);

            return new LeadTimeSupplierInsight
            {
                ProductId = productId,
                SupplierIds = supplierIds.Distinct().OrderBy(id => id).ToList(),
                SupplierCount = supplierIds.Distinct().Count(),
                AverageLeadTimeDays = averageLeadTimeDays,
                HasSingleSource = hasSingleSource
            };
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

        private static int CalculateLeadTimeDays(DateOnly expectedDeliveryDate, DateOnly actualDeliveryDate)
        {
            var varianceDays = actualDeliveryDate.DayNumber - expectedDeliveryDate.DayNumber;
            return Math.Max(varianceDays, 0);
        }

        public sealed class LeadTimeSupplierInsight
        {
            public int ProductId { get; set; }
            public List<int> SupplierIds { get; set; } = new();
            public int SupplierCount { get; set; }
            public int AverageLeadTimeDays { get; set; }
            public bool HasSingleSource { get; set; }
        }
    }
}
