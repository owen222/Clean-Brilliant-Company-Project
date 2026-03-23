using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Text.Json;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/inventory-movement-analysis")]
    public sealed class InventoryMovementAnalysisController : ControllerBase
    {
        private const int DefaultAnalysisWindowDays = 90;
        private static readonly TimeSpan GenerationTimeout = TimeSpan.FromSeconds(12);
        private static readonly TimeSpan MetricsLookupTimeout = TimeSpan.FromSeconds(2);
        private static readonly object PreferredSnapshotCacheLock = new();
        private static readonly string PreferredSnapshotCachePath =
            Path.Combine(AppContext.BaseDirectory, "App_Data", "inventory-movement-analysis-cache.json");
        private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };
        private static CachedPreferredSnapshots? _preferredSnapshotCache;

        private readonly IInventoryMovementAnalysisService _analysisService;
        private readonly IInventoryMovementSnapshotMapper _snapshotMapper;
        private readonly ProductManager _productManager;
        private readonly NpgsqlDataSource _dataSource;

        public InventoryMovementAnalysisController(
            IInventoryMovementAnalysisService analysisService,
            IInventoryMovementSnapshotMapper snapshotMapper,
            ProductManager productManager,
            NpgsqlDataSource dataSource)
        {
            _analysisService = analysisService;
            _snapshotMapper = snapshotMapper;
            _productManager = productManager;
            _dataSource = dataSource;
        }

        [HttpPost("snapshots/generate")]
        public async Task<IActionResult> GenerateSnapshots([FromBody] GenerateSnapshotsRequest? request)
        {
            var hasExplicitRange = request?.StartDate is not null || request?.EndDate is not null;
            if (request?.StartDate is null ^ request?.EndDate is null)
                return BadRequest(new { success = false, message = "StartDate and EndDate must be provided together." });
            if (hasExplicitRange && request!.EndDate < request.StartDate)
                return BadRequest(new { success = false, message = "EndDate cannot be before StartDate." });

            var generationRange = hasExplicitRange
                ? CreateDateRange(request!.StartDate!.Value, request.EndDate!.Value)
                : GetCurrentAnalysisDateRange();
            List<InventoryMovementSnapshot> snapshots;
            var usedExistingSnapshots = false;
            var responseRange = generationRange;

            try
            {
                snapshots = await _analysisService
                    .GenerateMovementSnapshots(generationRange)
                    .WaitAsync(GenerationTimeout);
                if (!hasExplicitRange)
                    CachePreferredSnapshots(generationRange, snapshots);
            }
            catch
            {
                if (!hasExplicitRange)
                {
                    var preferredSnapshots = await TryLoadPreferredSnapshots();
                    if (preferredSnapshots is not null)
                    {
                        snapshots = preferredSnapshots.Value.Snapshots;
                        usedExistingSnapshots = snapshots.Count > 0;
                        responseRange = preferredSnapshots.Value.Range;
                    }
                    else
                    {
                        snapshots = new List<InventoryMovementSnapshot>();
                        usedExistingSnapshots = false;
                    }
                }
                else
                {
                    try
                    {
                        snapshots = await _snapshotMapper
                            .FindByPeriod(generationRange.StartDate, generationRange.EndDate)
                            .WaitAsync(MetricsLookupTimeout);
                        usedExistingSnapshots = snapshots.Count > 0;
                        responseRange = usedExistingSnapshots ? generationRange : responseRange;
                    }
                    catch
                    {
                        snapshots = new List<InventoryMovementSnapshot>();
                        usedExistingSnapshots = false;
                    }
                }

                if (!usedExistingSnapshots)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                    {
                        success = false,
                        message = "Unable to generate or load inventory movement snapshots right now.",
                        periodStart = generationRange.StartDate,
                        periodEnd = generationRange.EndDate
                    });
                }
            }

            return Ok(new
            {
                success = true,
                generated = !usedExistingSnapshots,
                periodStart = responseRange.StartDate,
                periodEnd = responseRange.EndDate,
                count = snapshots.Count,
                data = snapshots.Select(MapSnapshot)
            });
        }

        [HttpGet("snapshots")]
        public async Task<IActionResult> GetSnapshots([FromQuery] DateOnly? startDate, [FromQuery] DateOnly? endDate)
        {
            if (startDate is null ^ endDate is null)
                return BadRequest(new { success = false, message = "StartDate and EndDate must be provided together." });
            if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
                return BadRequest(new { success = false, message = "EndDate cannot be before StartDate." });

            if (!startDate.HasValue && !endDate.HasValue)
            {
                if (TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots))
                {
                    return Ok(new
                    {
                        success = true,
                        periodStart = cachedPreferredSnapshots.Range.StartDate,
                        periodEnd = cachedPreferredSnapshots.Range.EndDate,
                        count = cachedPreferredSnapshots.Snapshots.Count,
                        data = cachedPreferredSnapshots.Snapshots.Select(MapSnapshot)
                    });
                }

                var preferredSnapshots = await TryLoadPreferredSnapshots();
                if (preferredSnapshots is not null)
                {
                    return Ok(new
                    {
                        success = true,
                        periodStart = preferredSnapshots.Value.Range.StartDate,
                        periodEnd = preferredSnapshots.Value.Range.EndDate,
                        count = preferredSnapshots.Value.Snapshots.Count,
                        data = preferredSnapshots.Value.Snapshots.Select(MapSnapshot)
                    });
                }

                var fallbackRange = GetCurrentAnalysisDateRange();
                return Ok(new
                {
                    success = true,
                    periodStart = fallbackRange.StartDate,
                    periodEnd = fallbackRange.EndDate,
                    count = 0,
                    data = Array.Empty<object>()
                });
            }

            var dateRange = await ResolveRequestedOrPreferredDateRange(startDate, endDate);
            var snapshots = await _snapshotMapper.FindByPeriod(dateRange.StartDate, dateRange.EndDate);

            return Ok(new
            {
                success = true,
                periodStart = dateRange.StartDate,
                periodEnd = dateRange.EndDate,
                count = snapshots.Count,
                data = snapshots.Select(MapSnapshot)
            });
        }

        [HttpGet("top-fast")]
        public Task<IActionResult> GetTopFastMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.FAST, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("top-slow")]
        public Task<IActionResult> GetTopSlowMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.SLOW, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("top-non-moving")]
        public Task<IActionResult> GetTopNonMoving(
            [FromQuery] DateOnly? startDate = null,
            [FromQuery] DateOnly? endDate = null,
            [FromQuery] int n = 10,
            [FromQuery] decimal minVelocity = 0m,
            [FromQuery] decimal? maxVelocity = null)
        {
            return GetRankings(MovementCategory.NON_MOVING, startDate, endDate, n, minVelocity, maxVelocity);
        }

        [HttpGet("clearance-recommendations")]
        public async Task<IActionResult> GetClearanceRecommendations([FromQuery] DateOnly? asOf = null, [FromQuery] int limit = 10)
        {
            if (limit <= 0)
                return BadRequest(new { success = false, message = "Limit must be greater than 0." });

            var effectiveAsOf = asOf ?? (await ResolvePreferredDateRange()).EndDate;
            var products = await _analysisService.RecommendClearanceProducts(effectiveAsOf, limit);
            if (products.Count == 0)
            {
                return Ok(new
                {
                    success = true,
                    asOf = effectiveAsOf,
                    count = 0,
                    data = Array.Empty<object>()
                });
            }

            var dateRange = new DateRange(effectiveAsOf.AddDays(-(DefaultAnalysisWindowDays - 1)), effectiveAsOf);
            IReadOnlyDictionary<int, InventoryMovementSnapshot> snapshotsByProductId = new Dictionary<int, InventoryMovementSnapshot>();

            try
            {
                var snapshots = await _snapshotMapper
                    .FindByPeriod(dateRange.StartDate, dateRange.EndDate)
                    .WaitAsync(MetricsLookupTimeout);
                snapshotsByProductId = snapshots
                    .GroupBy(snapshot => snapshot.ProductId)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .OrderByDescending(snapshot => snapshot.GeneratedAt)
                            .First());
            }
            catch
            {
                snapshotsByProductId = new Dictionary<int, InventoryMovementSnapshot>();
            }

            return Ok(new
            {
                success = true,
                asOf = effectiveAsOf,
                count = products.Count,
                data = await BuildClearanceRows(products, snapshotsByProductId, effectiveAsOf)
            });
        }

        private async Task<IActionResult> GetRankings(
            MovementCategory category,
            DateOnly? startDate,
            DateOnly? endDate,
            int n,
            decimal minVelocity,
            decimal? maxVelocity)
        {
            if (startDate is null ^ endDate is null)
                return BadRequest(new { success = false, message = "StartDate and EndDate must be provided together." });
            if (startDate.HasValue && endDate.HasValue && endDate.Value < startDate.Value)
                return BadRequest(new { success = false, message = "EndDate cannot be before StartDate." });

            if (n <= 0)
                return BadRequest(new { success = false, message = "n must be greater than 0." });

            if (minVelocity < 0)
                return BadRequest(new { success = false, message = "MinVelocity cannot be negative." });

            var effectiveMaxVelocity = maxVelocity ?? decimal.MaxValue;
            if (effectiveMaxVelocity < minVelocity)
                return BadRequest(new { success = false, message = "MaxVelocity cannot be less than MinVelocity." });

            var dateRange = await ResolveRequestedOrPreferredDateRange(startDate, endDate);
            var filter = new MovementFilter
            {
                Category = category,
                MinVelocity = minVelocity,
                MaxVelocity = effectiveMaxVelocity,
                StartDate = dateRange.StartDate,
                EndDate = dateRange.EndDate
            };

            var rankings = category switch
            {
                MovementCategory.FAST => await _analysisService.GetTopFastMoving(dateRange, filter, n),
                MovementCategory.SLOW => await _analysisService.GetTopSlowMoving(dateRange, filter, n),
                _ => await _analysisService.GetTopNonMoving(dateRange, filter, n)
            };

            if (rankings.Count == 0)
            {
                rankings = await BuildCachedRankings(dateRange, filter, category, n);
            }

            return Ok(new
            {
                success = true,
                periodStart = dateRange.StartDate,
                periodEnd = dateRange.EndDate,
                count = rankings.Count,
                data = rankings.Select(entry => new
                {
                    rank = entry.Rank,
                    productId = entry.ProductId,
                    productName = entry.ProductName,
                    salesVelocity = entry.SalesVelocity,
                    daysInStock = entry.DaysInStock,
                    receivedDate = dateRange.EndDate.AddDays(-entry.DaysInStock),
                    movementCategory = entry.MovementCategory.ToString(),
                    daysSinceLastOutbound = entry.DaysSinceLastOutbound
                })
            });
        }

        private async Task<DateRange> ResolveRequestedOrPreferredDateRange(DateOnly? startDate, DateOnly? endDate)
        {
            if (startDate.HasValue && endDate.HasValue)
                return CreateDateRange(startDate.Value, endDate.Value);

            return await ResolvePreferredDateRange();
        }

        private async Task<DateRange> ResolvePreferredDateRange()
        {
            if (TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots))
                return cachedPreferredSnapshots.Range;

            return await TryGetPreferredSnapshotDateRange() ?? GetCurrentAnalysisDateRange();
        }

        private static DateRange GetCurrentAnalysisDateRange()
        {
            var endDate = DateOnly.FromDateTime(DateTime.Today);
            return new DateRange(endDate.AddDays(-(DefaultAnalysisWindowDays - 1)), endDate);
        }

        private async Task<DateRange?> TryGetPreferredSnapshotDateRange()
        {
            const string sql = @"
                WITH stocked_products AS (
                    SELECT COUNT(DISTINCT product_id) AS stocked_count
                    FROM product_batch
                    WHERE quantity > 0
                ),
                period_counts AS (
                    SELECT period_start,
                           period_end,
                           COUNT(DISTINCT product_id) AS snapshot_count,
                           MAX(generated_at) AS latest_generated_at
                    FROM clean_brilliant_company.inventory_movement_snapshot
                    GROUP BY period_start, period_end
                )
                SELECT period_start,
                       period_end
                FROM period_counts, stocked_products
                ORDER BY CASE
                             WHEN stocked_count > 0 AND snapshot_count >= stocked_count THEN 0
                             ELSE 1
                         END,
                         period_end DESC,
                         latest_generated_at DESC
                LIMIT 1;";

            try
            {
                using var cts = new CancellationTokenSource(MetricsLookupTimeout);
                await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.CommandTimeout = (int)MetricsLookupTimeout.TotalSeconds;

                await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
                if (!await reader.ReadAsync(cts.Token) || reader.IsDBNull(0) || reader.IsDBNull(1))
                    return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                        ? cachedPreferredSnapshots.Range
                        : null;

                return new DateRange(
                    reader.GetFieldValue<DateOnly>(0),
                    reader.GetFieldValue<DateOnly>(1));
            }
            catch
            {
                return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                    ? cachedPreferredSnapshots.Range
                    : null;
            }
        }

        private static DateRange CreateDateRange(DateOnly startDate, DateOnly endDate)
        {
            if (endDate < startDate)
                throw new ArgumentException("EndDate cannot be before StartDate.");

            return new DateRange(startDate, endDate);
        }

        private async Task<(DateRange Range, List<InventoryMovementSnapshot> Snapshots)?> TryLoadPreferredSnapshots()
        {
            const string sql = @"
                WITH stocked_products AS (
                    SELECT COUNT(DISTINCT product_id) AS stocked_count
                    FROM product_batch
                    WHERE quantity > 0
                ),
                period_counts AS (
                    SELECT period_start,
                           period_end,
                           COUNT(DISTINCT product_id) AS snapshot_count,
                           MAX(generated_at) AS latest_generated_at
                    FROM clean_brilliant_company.inventory_movement_snapshot
                    GROUP BY period_start, period_end
                ),
                preferred_period AS (
                    SELECT period_start,
                           period_end
                    FROM period_counts, stocked_products
                    ORDER BY CASE
                                 WHEN stocked_count > 0 AND snapshot_count >= stocked_count THEN 0
                                 ELSE 1
                             END,
                             period_end DESC,
                             latest_generated_at DESC
                    LIMIT 1
                )
                SELECT snapshot_id,
                       product_id,
                       period_start,
                       period_end,
                       total_outbound_qty,
                       sales_velocity,
                       days_in_stock,
                       movement_category::text AS movement_category_text,
                       generated_at
                FROM clean_brilliant_company.inventory_movement_snapshot
                WHERE (period_start, period_end) IN (
                    SELECT period_start, period_end
                    FROM preferred_period
                )
                ORDER BY product_id, generated_at DESC, snapshot_id DESC;";

            try
            {
                using var cts = new CancellationTokenSource(MetricsLookupTimeout);
                await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.CommandTimeout = (int)MetricsLookupTimeout.TotalSeconds;

                await using var reader = await cmd.ExecuteReaderAsync(cts.Token);
                var snapshots = new List<InventoryMovementSnapshot>();
                DateRange? range = null;

                while (await reader.ReadAsync(cts.Token))
                {
                    var snapshot = new InventoryMovementSnapshot(
                        productId: reader.GetInt32(1),
                        periodStart: reader.GetFieldValue<DateOnly>(2),
                        periodEnd: reader.GetFieldValue<DateOnly>(3),
                        totalOutboundQty: reader.GetInt32(4),
                        salesVelocity: reader.GetDecimal(5),
                        daysInStock: reader.GetInt32(6),
                        movementCategory: Enum.Parse<MovementCategory>(reader.GetString(7), ignoreCase: false),
                        generatedAt: reader.GetDateTime(8),
                        inventorySnapshotId: reader.GetInt32(0));

                    snapshots.Add(snapshot);
                    range ??= new DateRange(snapshot.PeriodStart, snapshot.PeriodEnd);
                }

                if (range is null)
                {
                    return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                        ? (cachedPreferredSnapshots.Range, cachedPreferredSnapshots.Snapshots.ToList())
                        : null;
                }

                CachePreferredSnapshots(range, snapshots);
                return (range, snapshots);
            }
            catch
            {
                return TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots)
                    ? (cachedPreferredSnapshots.Range, cachedPreferredSnapshots.Snapshots.ToList())
                    : null;
            }
        }

        private static void CachePreferredSnapshots(DateRange range, IReadOnlyList<InventoryMovementSnapshot> snapshots)
        {
            if (snapshots.Count == 0)
                return;

            var snapshotCopies = snapshots.ToList();

            lock (PreferredSnapshotCacheLock)
            {
                _preferredSnapshotCache = new CachedPreferredSnapshots(range, snapshotCopies);
            }

            TryPersistPreferredSnapshots(_preferredSnapshotCache);
        }

        private static bool TryGetCachedPreferredSnapshots(out CachedPreferredSnapshots cachedPreferredSnapshots)
        {
            lock (PreferredSnapshotCacheLock)
            {
                if (_preferredSnapshotCache is not null)
                {
                    cachedPreferredSnapshots = _preferredSnapshotCache;
                    return true;
                }
            }

            var persistedCache = TryLoadPersistedPreferredSnapshots();
            if (persistedCache is not null)
            {
                lock (PreferredSnapshotCacheLock)
                {
                    _preferredSnapshotCache = persistedCache;
                    cachedPreferredSnapshots = persistedCache;
                    return true;
                }
            }

            cachedPreferredSnapshots = null!;
            return false;
        }

        private static void TryPersistPreferredSnapshots(CachedPreferredSnapshots? cache)
        {
            if (cache is null)
                return;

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
                            MovementCategory = snapshot.MovementCategory.ToString(),
                            GeneratedAt = snapshot.GeneratedAt
                        })
                        .ToList()
                };

                System.IO.File.WriteAllText(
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
                if (!System.IO.File.Exists(PreferredSnapshotCachePath))
                    return null;

                var payload = JsonSerializer.Deserialize<CachedPreferredSnapshotsPayload>(
                    System.IO.File.ReadAllText(PreferredSnapshotCachePath),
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
                        movementCategory: Enum.Parse<MovementCategory>(snapshot.MovementCategory, ignoreCase: false),
                        generatedAt: snapshot.GeneratedAt,
                        inventorySnapshotId: snapshot.InventorySnapshotId))
                    .ToList();

                return new CachedPreferredSnapshots(range, snapshots);
            }
            catch
            {
                return null;
            }
        }

        private async Task<List<ProductRankingEntry>> BuildCachedRankings(
            DateRange dateRange,
            MovementFilter filter,
            MovementCategory targetCategory,
            int limit)
        {
            if (!TryGetCachedPreferredSnapshots(out var cachedPreferredSnapshots))
                return new List<ProductRankingEntry>();

            if (cachedPreferredSnapshots.Range.StartDate != dateRange.StartDate
                || cachedPreferredSnapshots.Range.EndDate != dateRange.EndDate)
            {
                return new List<ProductRankingEntry>();
            }

            Dictionary<int, string> productNamesById;
            try
            {
                productNamesById = (await _productManager.ListProducts())
                    .GroupBy(product => product.ProductId)
                    .ToDictionary(group => group.Key, group => group.First().Name);
            }
            catch
            {
                productNamesById = new Dictionary<int, string>();
            }

            var orderedSnapshots = cachedPreferredSnapshots.Snapshots
                .Where(snapshot => snapshot.MovementCategory == targetCategory)
                .Where(snapshot => snapshot.SalesVelocity >= filter.MinVelocity && snapshot.SalesVelocity <= filter.MaxVelocity)
                .GroupBy(snapshot => snapshot.ProductId)
                .Select(group => group
                    .OrderByDescending(snapshot => snapshot.GeneratedAt)
                    .First());

            var ordered = targetCategory == MovementCategory.FAST
                ? orderedSnapshots
                    .OrderByDescending(snapshot => snapshot.SalesVelocity)
                    .ThenByDescending(snapshot => snapshot.TotalOutboundQty)
                    .ThenBy(snapshot => snapshot.ProductId)
                : orderedSnapshots
                    .OrderByDescending(snapshot => snapshot.DaysInStock)
                    .ThenBy(snapshot => snapshot.ProductId);

            return ordered
                .Take(limit)
                .Select((snapshot, index) => new ProductRankingEntry
                {
                    ProductId = snapshot.ProductId,
                    ProductName = productNamesById.TryGetValue(snapshot.ProductId, out var productName)
                        ? productName
                        : $"Product {snapshot.ProductId}",
                    SalesVelocity = snapshot.SalesVelocity,
                    DaysInStock = snapshot.DaysInStock,
                    MovementCategory = snapshot.MovementCategory,
                    Rank = index + 1,
                    DaysSinceLastOutbound = snapshot.DaysInStock
                })
                .ToList();
        }

        private static object MapSnapshot(InventoryMovementSnapshot snapshot)
        {
            return new
            {
                inventorySnapshotId = snapshot.InventorySnapshotId,
                productId = snapshot.ProductId,
                periodStart = snapshot.PeriodStart,
                periodEnd = snapshot.PeriodEnd,
                totalOutboundQty = snapshot.TotalOutboundQty,
                salesVelocity = snapshot.SalesVelocity,
                daysInStock = snapshot.DaysInStock,
                movementCategory = snapshot.MovementCategory.ToString(),
                generatedAt = snapshot.GeneratedAt
            };
        }

        private async Task<List<object>> BuildClearanceRows(
            IEnumerable<Product> products,
            IReadOnlyDictionary<int, InventoryMovementSnapshot> snapshotsByProductId,
            DateOnly asOf)
        {
            var rowTasks = products.Select(async product =>
            {
                snapshotsByProductId.TryGetValue(product.ProductId, out var snapshot);

                var daysSinceLastOutbound = snapshot?.DaysInStock ?? 0;
                if (snapshot is not null)
                {
                    try
                    {
                        daysSinceLastOutbound = await _analysisService
                            .DaysSinceLastOutbound(product.ProductId, asOf)
                            .WaitAsync(MetricsLookupTimeout);
                    }
                    catch
                    {
                        daysSinceLastOutbound = snapshot.DaysInStock;
                    }
                }

                return (object)new
                {
                    productId = product.ProductId,
                    name = product.Name,
                    description = product.Description,
                    movementCategory = snapshot?.MovementCategory.ToString() ?? "UNKNOWN",
                    daysSinceLastOutbound,
                    unitCost = product.UnitCost,
                    sellPrice = product.SellPrice
                };
            });

            return (await Task.WhenAll(rowTasks)).ToList();
        }

        public sealed class GenerateSnapshotsRequest
        {
            public DateOnly? StartDate { get; set; }
            public DateOnly? EndDate { get; set; }
        }

        private sealed class CachedPreferredSnapshots
        {
            public CachedPreferredSnapshots(DateRange range, IReadOnlyList<InventoryMovementSnapshot> snapshots)
            {
                Range = range;
                Snapshots = snapshots;
            }

            public DateRange Range { get; }
            public IReadOnlyList<InventoryMovementSnapshot> Snapshots { get; }
        }

        private sealed class CachedPreferredSnapshotsPayload
        {
            public DateOnly PeriodStart { get; set; }
            public DateOnly PeriodEnd { get; set; }
            public List<CachedSnapshotPayload> Snapshots { get; set; } = new();
        }

        private sealed class CachedSnapshotPayload
        {
            public int InventorySnapshotId { get; set; }
            public int ProductId { get; set; }
            public DateOnly PeriodStart { get; set; }
            public DateOnly PeriodEnd { get; set; }
            public int TotalOutboundQty { get; set; }
            public decimal SalesVelocity { get; set; }
            public int DaysInStock { get; set; }
            public string MovementCategory { get; set; } = string.Empty;
            public DateTime GeneratedAt { get; set; }
        }
    }
}
