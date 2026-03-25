using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using CleanBrilliant.DTO;
using ProductRankingEntryDto = CleanBrilliant.DTO.ProductRankingEntry;

namespace CleanBrilliant.Domain.Control
{
    public sealed class MovementRankingManager : IMovementRankingService
    {
        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;
        private readonly IProductQuery _productQuery;

        public MovementRankingManager(
            IInventoryMovementSnapshotMapper snapshotMapper,
            IProductQuery productQuery)
        {
            _snapshotMapper = snapshotMapper;
            _productQuery = productQuery;
        }

        public async Task<List<ProductRankingEntryDto>> GetTopFastMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);
            return await RankSnapshots(snapshots, dateRange, EnsureFilter(filter, MovementCategory.FAST, dateRange), n);
        }

        public async Task<List<ProductRankingEntryDto>> GetTopSlowMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);
            return await RankSnapshots(snapshots, dateRange, EnsureFilter(filter, MovementCategory.SLOW, dateRange), n);
        }

        public async Task<List<ProductRankingEntryDto>> GetTopNonMoving(DateRange dateRange, MovementFilter filter, int n)
        {
            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);
            return await RankSnapshots(snapshots, dateRange, EnsureFilter(filter, MovementCategory.NON_MOVING, dateRange), n);
        }

        public async Task<List<ProductRankingEntryDto>> RankSnapshots(
            IReadOnlyList<InventoryMovementSnapshot> snapshots,
            DateRange dateRange,
            MovementFilter filter,
            int n)
        {
            if (n <= 0 || snapshots.Count == 0)
                return new List<ProductRankingEntryDto>();

            var effectiveFilter = EnsureFilter(filter, filter.Category, dateRange);
            var productNamesById = await LoadProductNames();

            var latestSnapshots = snapshots
                .GroupBy(snapshot => snapshot.ProductId)
                .Select(group => group
                    .OrderByDescending(snapshot => snapshot.GeneratedAt)
                    .First())
                .Where(snapshot => snapshot.MovementCategory == effectiveFilter.Category)
                .Where(snapshot => snapshot.PeriodStart >= effectiveFilter.StartDate && snapshot.PeriodEnd <= effectiveFilter.EndDate)
                .Where(snapshot => snapshot.SalesVelocity >= effectiveFilter.MinVelocity && snapshot.SalesVelocity <= effectiveFilter.MaxVelocity)
                .ToList();

            var ordered = effectiveFilter.Category == MovementCategory.FAST
                ? latestSnapshots
                    .OrderByDescending(snapshot => snapshot.SalesVelocity)
                    .ThenByDescending(snapshot => snapshot.TotalOutboundQty)
                    .ThenBy(snapshot => snapshot.ProductId)
                : latestSnapshots
                    .OrderByDescending(snapshot => snapshot.DaysSinceLastOutbound)
                    .ThenByDescending(snapshot => snapshot.DaysInStock)
                    .ThenBy(snapshot => snapshot.ProductId);

            return ordered
                .Take(n)
                .Select((snapshot, index) => new ProductRankingEntryDto
                {
                    ProductId = snapshot.ProductId,
                    ProductName = productNamesById.TryGetValue(snapshot.ProductId, out var name)
                        ? name
                        : $"Product {snapshot.ProductId}",
                    TotalOutboundQty = snapshot.TotalOutboundQty,
                    SalesVelocity = snapshot.SalesVelocity,
                    LastOutboundDate = snapshot.LastOutboundDate,
                    CurrentStock = snapshot.CurrentStock,
                    DaysInStock = snapshot.DaysInStock,
                    MovementCategory = snapshot.MovementCategory.ToString(),
                    Rank = index + 1,
                    DaysSinceLastOutbound = snapshot.DaysSinceLastOutbound
                })
                .ToList();
        }

        private async Task<Dictionary<int, string>> LoadProductNames()
        {
            try
            {
                return (await _productQuery.ListProductCatalog())
                    .GroupBy(product => product.Id)
                    .ToDictionary(group => group.Key, group => group.First().Name);
            }
            catch
            {
                return new Dictionary<int, string>();
            }
        }

        private static MovementFilter EnsureFilter(MovementFilter filter, MovementCategory category, DateRange dateRange)
        {
            return new MovementFilter
            {
                Category = category,
                MinVelocity = filter.MinVelocity,
                MaxVelocity = filter.MaxVelocity,
                StartDate = filter.StartDate == default ? dateRange.StartDate : filter.StartDate,
                EndDate = filter.EndDate == default ? dateRange.EndDate : filter.EndDate
            };
        }
    }
}
