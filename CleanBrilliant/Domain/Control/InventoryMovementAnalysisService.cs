using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.ValueObject;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using ProductRankingEntryDto = CleanBrilliant.DTO.ProductRankingEntry;

namespace CleanBrilliant.Domain.Control
{
    public sealed class InventoryMovementAnalysisService : IInventoryMovementAnalysisService
    {
        private const int DefaultAnalysisWindowDays = 90;
        private static readonly object PreferredSnapshotCacheLock = new();
        private static readonly string PreferredSnapshotCachePath =
            Path.Combine(AppContext.BaseDirectory, "App_Data", "inventory-movement-analysis-cache.json");
        private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

        private static CachedPreferredSnapshots? _preferredSnapshotCache;

        private readonly IMovementSnapshotService _movementSnapshotService;
        private readonly IMovementRankingService _movementRankingService;
        private readonly IProductQuery _productQuery;
        private readonly ILogger<InventoryMovementAnalysisService> _logger;

        public InventoryMovementAnalysisService(
            IMovementSnapshotService movementSnapshotService,
            IMovementRankingService movementRankingService,
            IProductQuery productQuery,
            ILogger<InventoryMovementAnalysisService> logger)
        {
            _movementSnapshotService = movementSnapshotService;
            _movementRankingService = movementRankingService;
            _productQuery = productQuery;
            _logger = logger;
        }

        public async Task<(DateRange Range, bool Generated, List<InventoryMovementSnapshot> Snapshots)> GenerateSnapshots(DateRange? dateRange = null)
        {
            var hasExplicitRange = dateRange is not null;
            var range = dateRange ?? GetCurrentAnalysisDateRange();

            try
            {
                var snapshots = await _movementSnapshotService.GenerateMovementSnapshots(range);
                var batch = (Range: range, Generated: true, Snapshots: snapshots);

                if (!hasExplicitRange && snapshots.Count > 0)
                    CachePreferredSnapshots((range, snapshots));

                return batch;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inventory movement snapshot generation failed for range {StartDate} to {EndDate}.", range.StartDate, range.EndDate);

                var currentRangeFallback = await TryLoadSnapshots(range);
                if (currentRangeFallback.Count > 0)
                {
                    if (!hasExplicitRange)
                    {
                        CachePreferredSnapshots((range, currentRangeFallback));
                    }

                    return (range, false, currentRangeFallback);
                }

                if (hasExplicitRange)
                {
                    return (range, false, new List<InventoryMovementSnapshot>());
                }

                var preferredBatch = await TryLoadPreferredSnapshots();
                if (preferredBatch is not null)
                    return (preferredBatch.Value.Range, false, preferredBatch.Value.Snapshots);

                return (range, false, new List<InventoryMovementSnapshot>());
            }
        }

        public async Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)> GetSnapshots(DateRange? dateRange = null)
        {
            if (dateRange is not null)
            {
                var snapshots = await TryLoadSnapshots(dateRange);
                return (dateRange, snapshots);
            }

            var currentRange = GetCurrentAnalysisDateRange();
            var currentSnapshots = await TryLoadSnapshots(currentRange);
            if (currentSnapshots.Count > 0)
            {
                CachePreferredSnapshots((currentRange, currentSnapshots));
                return (currentRange, currentSnapshots);
            }

            var preferredBatch = await TryLoadPreferredSnapshots();
            if (preferredBatch is not null)
                return preferredBatch.Value;

            return (
                currentRange,
                new List<InventoryMovementSnapshot>());
        }

        public Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopFastMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n)
        {
            return GetRankings(dateRange, MovementCategory.FAST, minVelocity, maxVelocity, n);
        }

        public Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopSlowMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n)
        {
            return GetRankings(dateRange, MovementCategory.SLOW, minVelocity, maxVelocity, n);
        }

        public Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetTopNonMoving(DateRange? dateRange, decimal minVelocity, decimal? maxVelocity, int n)
        {
            return GetRankings(dateRange, MovementCategory.NON_MOVING, minVelocity, maxVelocity, n);
        }

        public async Task<(DateOnly AsOf, List<(Product Product, MovementCategory MovementCategory, int DaysSinceLastOutbound)> Recommendations)> GetClearanceRecommendations(DateOnly? asOf, int limit)
        {
            if (limit <= 0)
                return (asOf ?? GetCurrentAnalysisDateRange().EndDate, new List<(Product, MovementCategory, int)>());

            var preferredBatch = asOf is null
                ? await GetSnapshots()
                : await GetSnapshots(new DateRange(asOf.Value.AddDays(-(DefaultAnalysisWindowDays - 1)), asOf.Value));
            var effectiveAsOf = asOf ?? preferredBatch.Range.EndDate;
            var range = new DateRange(effectiveAsOf.AddDays(-(DefaultAnalysisWindowDays - 1)), effectiveAsOf);
            var batch = asOf is null && preferredBatch.Range == range
                ? preferredBatch
                : await GetSnapshots(range);

            if (batch.Snapshots.Count == 0)
                return (effectiveAsOf, new List<(Product, MovementCategory, int)>());

            var productsById = await LoadProductCatalog();
            var recommendations = batch.Snapshots
                .Where(snapshot => snapshot.MovementCategory != MovementCategory.FAST)
                .GroupBy(snapshot => snapshot.ProductId)
                .Select(group => group
                    .OrderByDescending(snapshot => snapshot.GeneratedAt)
                    .First())
                .OrderBy(snapshot => snapshot.MovementCategory == MovementCategory.NON_MOVING ? 0 : 1)
                .ThenByDescending(snapshot => snapshot.DaysSinceLastOutbound)
                .ThenByDescending(snapshot => snapshot.DaysInStock)
                .ThenBy(snapshot => snapshot.ProductId)
                .Take(limit)
                .Select(snapshot =>
                {
                    var product = productsById.TryGetValue(snapshot.ProductId, out var catalogProduct)
                        ? catalogProduct
                        : CreatePlaceholderProduct(snapshot.ProductId);

                    return (product, snapshot.MovementCategory, snapshot.DaysSinceLastOutbound);
                })
                .ToList();

            return (effectiveAsOf, recommendations);
        }

        private async Task<(DateRange Range, List<ProductRankingEntryDto> Rankings)> GetRankings(
            DateRange? dateRange,
            MovementCategory category,
            decimal minVelocity,
            decimal? maxVelocity,
            int n)
        {
            var batch = await GetSnapshots(dateRange);
            var filter = new MovementFilter
            {
                Category = category,
                MinVelocity = minVelocity,
                MaxVelocity = maxVelocity ?? decimal.MaxValue,
                StartDate = batch.Range.StartDate,
                EndDate = batch.Range.EndDate
            };

            var rankings = await _movementRankingService.RankSnapshots(
                batch.Snapshots,
                batch.Range,
                filter,
                n);

            return (batch.Range, rankings);
        }

        private async Task<List<InventoryMovementSnapshot>> TryLoadSnapshots(DateRange dateRange)
        {
            try
            {
                return await _movementSnapshotService.GetSnapshots(dateRange);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inventory movement snapshot read failed for range {StartDate} to {EndDate}.", dateRange.StartDate, dateRange.EndDate);

                if (TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                    && cachedPreferredSnapshots.Range == dateRange)
                {
                    return cachedPreferredSnapshots.Snapshots.ToList();
                }

                return new List<InventoryMovementSnapshot>();
            }
        }

        private async Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)?> TryLoadPreferredSnapshots()
        {
            try
            {
                var preferredSnapshots = await _movementSnapshotService.GetPreferredSnapshots();
                if (preferredSnapshots is null || preferredSnapshots.Value.Snapshots.Count == 0)
                    return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                        ? (
                            cachedPreferredSnapshots.Range,
                            cachedPreferredSnapshots.Snapshots.ToList())
                        : null;

                CachePreferredSnapshots(preferredSnapshots.Value);
                return (
                    preferredSnapshots.Value.Range,
                    preferredSnapshots.Value.Snapshots.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Inventory movement preferred snapshot lookup failed.");

                return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                    ? (
                        cachedPreferredSnapshots.Range,
                        cachedPreferredSnapshots.Snapshots.ToList())
                    : null;
            }
        }

        private async Task<Dictionary<int, Product>> LoadProductCatalog()
        {
            try
            {
                return (await _productQuery.ListProductCatalog())
                    .GroupBy(product => product.Id)
                    .ToDictionary(group => group.Key, group => MapProduct(group.First()));
            }
            catch
            {
                return new Dictionary<int, Product>();
            }
        }

        private static DateRange GetCurrentAnalysisDateRange()
        {
            var endDate = DateOnly.FromDateTime(DateTime.Today);
            return new DateRange(endDate.AddDays(-(DefaultAnalysisWindowDays - 1)), endDate);
        }

        private static void CachePreferredSnapshots((DateRange Range, List<InventoryMovementSnapshot> Snapshots) batch)
        {
            if (batch.Snapshots.Count == 0)
                return;

            NormalizeSnapshotCategories(batch.Snapshots);
            var cached = new CachedPreferredSnapshots(batch.Range, batch.Snapshots.ToList());
            lock (PreferredSnapshotCacheLock)
            {
                _preferredSnapshotCache = cached;
            }

            TryPersistPreferredSnapshots(cached);
        }

        private static bool TryGetCachedPreferredSnapshots(out CachedPreferredSnapshots cachedPreferredSnapshots)
        {
            lock (PreferredSnapshotCacheLock)
            {
                if (_preferredSnapshotCache is not null)
                {
                    NormalizeSnapshotCategories(_preferredSnapshotCache.Snapshots);
                    cachedPreferredSnapshots = _preferredSnapshotCache;
                    return true;
                }
            }

            var persistedCache = TryLoadPersistedPreferredSnapshots();
            if (persistedCache is not null)
            {
                lock (PreferredSnapshotCacheLock)
                {
                    NormalizeSnapshotCategories(persistedCache.Snapshots);
                    _preferredSnapshotCache = persistedCache;
                    cachedPreferredSnapshots = persistedCache;
                    return true;
                }
            }

            cachedPreferredSnapshots = null!;
            return false;
        }

        private static void TryPersistPreferredSnapshots(CachedPreferredSnapshots cache)
        {
            try
            {
                var directory = Path.GetDirectoryName(PreferredSnapshotCachePath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                var payload = new CachedPreferredSnapshotsPayload
                {
                    PeriodStart = cache.Range.StartDate,
                    PeriodEnd = cache.Range.EndDate,
                    Snapshots = cache.Snapshots
                        .Select(snapshot => new CachedSnapshotPayload
                        {
                            InventorySnapshotId = snapshot.InventorySnapshotId,
                            ProductId = snapshot.ProductId,
                            PeriodStart = snapshot.PeriodStart,
                            PeriodEnd = snapshot.PeriodEnd,
                            TotalOutboundQty = snapshot.TotalOutboundQty,
                            SalesVelocity = snapshot.SalesVelocity,
                            DaysInStock = snapshot.DaysInStock,
                            DaysSinceLastOutbound = snapshot.DaysSinceLastOutbound,
                            CurrentStock = snapshot.CurrentStock,
                            LastOutboundDate = snapshot.LastOutboundDate,
                            MovementCategory = snapshot.MovementCategory.ToString(),
                            GeneratedAt = snapshot.GeneratedAt
                        })
                        .ToList()
                };

                File.WriteAllText(
                    PreferredSnapshotCachePath,
                    JsonSerializer.Serialize(payload, CacheJsonOptions));
            }
            catch
            {
            }
        }

        private static CachedPreferredSnapshots? TryLoadPersistedPreferredSnapshots()
        {
            try
            {
                if (!File.Exists(PreferredSnapshotCachePath))
                    return null;

                var payload = JsonSerializer.Deserialize<CachedPreferredSnapshotsPayload>(
                    File.ReadAllText(PreferredSnapshotCachePath),
                    CacheJsonOptions);
                if (payload is null || payload.Snapshots.Count == 0)
                    return null;

                var range = new DateRange(payload.PeriodStart, payload.PeriodEnd);
                var snapshots = payload.Snapshots
                    .Select(snapshot => new InventoryMovementSnapshot(
                        productId: snapshot.ProductId,
                        periodStart: snapshot.PeriodStart,
                        periodEnd: snapshot.PeriodEnd,
                        totalOutboundQty: snapshot.TotalOutboundQty,
                        salesVelocity: snapshot.SalesVelocity,
                        daysInStock: snapshot.DaysInStock,
                        daysSinceLastOutbound: snapshot.DaysSinceLastOutbound ?? snapshot.DaysInStock,
                        movementCategory: ClassifyMovement(snapshot.DaysSinceLastOutbound ?? snapshot.DaysInStock),
                        generatedAt: snapshot.GeneratedAt,
                        inventorySnapshotId: snapshot.InventorySnapshotId))
                    .ToList();
                foreach (var snapshot in snapshots)
                {
                    var payloadSnapshot = payload.Snapshots.First(item => item.InventorySnapshotId == snapshot.InventorySnapshotId);
                    snapshot.SetCurrentStock(payloadSnapshot.CurrentStock ?? 0);
                    snapshot.SetLastOutboundDate(payloadSnapshot.LastOutboundDate);
                }
                NormalizeSnapshotCategories(snapshots);

                return new CachedPreferredSnapshots(range, snapshots);
            }
            catch
            {
                return null;
            }
        }

        private static void NormalizeSnapshotCategories(IEnumerable<InventoryMovementSnapshot> snapshots)
        {
            foreach (var snapshot in snapshots)
            {
                snapshot.SetMovementCategory(ClassifyMovement(snapshot.DaysSinceLastOutbound));
            }
        }

        private static MovementCategory ClassifyMovement(int daysSinceLastOutbound)
        {
            if (daysSinceLastOutbound >= 90)
                return MovementCategory.NON_MOVING;

            if (daysSinceLastOutbound >= 30)
                return MovementCategory.SLOW;

            return MovementCategory.FAST;
        }

        private static Product MapProduct(CleanBrilliant.DTO.ProductDTO product)
        {
            return new Product(
                product.Id,
                product.Name,
                product.Description,
                product.CategoryId,
                product.Volume,
                product.Weight,
                product.Ingredients,
                product.UnitCost,
                product.SellPrice);
        }

        private static Product CreatePlaceholderProduct(int productId)
        {
            return new Product(
                productId,
                $"Product {productId}",
                string.Empty,
                0,
                0m,
                0,
                string.Empty,
                0m,
                0m);
        }

        private sealed record CachedPreferredSnapshots(DateRange Range, List<InventoryMovementSnapshot> Snapshots);

        private sealed class CachedPreferredSnapshotsPayload
        {
            public DateOnly PeriodStart { get; init; }
            public DateOnly PeriodEnd { get; init; }
            public List<CachedSnapshotPayload> Snapshots { get; init; } = new();
        }

        private sealed class CachedSnapshotPayload
        {
            public int InventorySnapshotId { get; init; }
            public int ProductId { get; init; }
            public DateOnly PeriodStart { get; init; }
            public DateOnly PeriodEnd { get; init; }
            public int TotalOutboundQty { get; init; }
            public decimal SalesVelocity { get; init; }
            public int DaysInStock { get; init; }
            public int? DaysSinceLastOutbound { get; init; }
            public int? CurrentStock { get; init; }
            public DateOnly? LastOutboundDate { get; init; }
            public string MovementCategory { get; init; } = string.Empty;
            public DateTime GeneratedAt { get; init; }
        }
    }
}
