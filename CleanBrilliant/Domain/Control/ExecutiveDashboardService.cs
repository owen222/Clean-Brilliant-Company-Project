using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using CleanBrilliant.Domain.Entity;
using ProductRankingEntryDto = CleanBrilliant.DTO.ProductRankingEntry;

namespace CleanBrilliant.Domain.Control
{
    public class ExecutiveDashboardService : IExecutiveDashboardService
    {
        private readonly AppDbContext _db;
        private readonly StockManager _stockManager;
        private readonly IProductQuery _productQuery;
        private readonly IKpiConfigurationMapper _kpiConfigurationMapper;

        public ExecutiveDashboardService(
            AppDbContext db,
            StockManager stockManager,
            IProductQuery productQuery,
            IKpiConfigurationMapper kpiConfigurationMapper)
        {
            _db = db;
            _stockManager = stockManager;
            _productQuery = productQuery;
            _kpiConfigurationMapper = kpiConfigurationMapper;
        }

        public async Task<ExecutiveDashboardResponseDto> GetDashboardAsync(
            DateTime? startDate,
            DateTime? endDate,
            int topN = 5,
            string? movementCategory = null)
        {
            var start = startDate.HasValue
                ? DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc)
                : DateTime.UtcNow.Date.AddDays(-30);

            var end = endDate.HasValue
                ? DateTime.SpecifyKind(endDate.Value.Date.AddDays(1).AddTicks(-1), DateTimeKind.Utc)
                : DateTime.UtcNow;

            var totalTransactions = await _db.Transactions
                .CountAsync(t => t.Timestamp >= start && t.Timestamp <= end);

            var stocks = await _stockManager.ListStock();
            var stockoutCount = stocks.Count(s => s.CurrentQuantity == 0);
            var lowStockCount = stocks.Count(s => s.IsLowStock && s.CurrentQuantity > 0);

            var activeKpis = await _kpiConfigurationMapper.GetActiveAsync();

            var productCatalog = await _productQuery.ListProductCatalog();
            var productNameMap = productCatalog.ToDictionary(p => p.Id, p => p.Name);

            var snapshots = await _db.InventoryMovementSnapshots
                .Where(s => s.PeriodStart <= DateOnly.FromDateTime(end)
                         && s.PeriodEnd >= DateOnly.FromDateTime(start))
                .ToListAsync();

            var lastOutboundMap = await _db.Transactions
                .Where(t => t.Timestamp <= end && t.QuantityChange < 0)
                .GroupBy(t => t.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    LastOutboundTimestamp = g.Max(t => t.Timestamp)
                })
                .ToDictionaryAsync(x => x.ProductId, x => x.LastOutboundTimestamp);

            // NEW: choose one current snapshot per product
            var currentSnapshots = snapshots
                .GroupBy(s => s.ProductId)
                .Select(g => g
                    .OrderByDescending(s => s.GeneratedAt)
                    .ThenByDescending(s => s.PeriodEnd)
                    .ThenByDescending(s => s.PeriodStart)
                    .First())
                .ToList();

            List<ProductRankingEntryDto> BuildRankings(
                string category,
                IEnumerable<InventoryMovementSnapshot> source)
            {
                return source
                    .Take(topN)
                    .Select((s, index) => new ProductRankingEntryDto
                    {
                        ProductId = s.ProductId,
                        ProductName = productNameMap.TryGetValue(s.ProductId, out var name)
                            ? name
                            : $"Product {s.ProductId}",
                        TotalOutboundQty = s.TotalOutboundQty,
                        SalesVelocity = s.SalesVelocity,
                        DaysInStock = s.DaysInStock,
                        MovementCategory = category,
                        Rank = index + 1,
                        DaysSinceLastOutbound = lastOutboundMap.TryGetValue(s.ProductId, out var lastOutbound)
                            ? Math.Max(0, (end.Date - lastOutbound.Date).Days)
                            : s.DaysInStock
                    })
                    .ToList();
            }

            var fastSource = currentSnapshots
                .Where(s => string.Equals(s.MovementCategory.ToString(), "FAST", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.SalesVelocity)
                .ThenByDescending(s => s.TotalOutboundQty);

            var slowSource = currentSnapshots
                .Where(s => string.Equals(s.MovementCategory.ToString(), "SLOW", StringComparison.OrdinalIgnoreCase))
                .OrderBy(s => s.SalesVelocity)
                .ThenByDescending(s => s.DaysInStock);

            var nonMovingSource = currentSnapshots
                .Where(s => string.Equals(s.MovementCategory.ToString(), "NON_MOVING", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(s => s.DaysInStock)
                .ThenBy(s => s.SalesVelocity);

            var fast = BuildRankings("FAST", fastSource);
            var slow = BuildRankings("SLOW", slowSource);
            var nonMoving = BuildRankings("NON_MOVING", nonMovingSource);

            var clearanceRecommendations = BuildClearanceRecommendations(currentSnapshots, productCatalog);

            var normalizedCategory = movementCategory?.Trim().ToUpperInvariant();

            if (!string.IsNullOrWhiteSpace(normalizedCategory))
            {
                if (normalizedCategory == "FAST")
                {
                    slow = new List<ProductRankingEntryDto>();
                    nonMoving = new List<ProductRankingEntryDto>();
                }
                else if (normalizedCategory == "SLOW")
                {
                    fast = new List<ProductRankingEntryDto>();
                    nonMoving = new List<ProductRankingEntryDto>();
                }
                else if (normalizedCategory == "NON_MOVING")
                {
                    fast = new List<ProductRankingEntryDto>();
                    slow = new List<ProductRankingEntryDto>();
                }
            }

            return new ExecutiveDashboardResponseDto
            {
                Summary = new DashboardSummaryDto
                {
                    PeriodStart = start,
                    PeriodEnd = end,
                    TotalTransactions = totalTransactions,
                    StockoutCount = stockoutCount,
                    LowStockCount = lowStockCount
                },
                ActiveKpis = activeKpis,
                TopFastMoving = fast,
                TopSlowMoving = slow,
                TopNonMoving = nonMoving,
                ClearanceRecommendations = clearanceRecommendations
            };
        }

        private List<ProductDTO> BuildClearanceRecommendations(
            List<InventoryMovementSnapshot> currentSnapshots,
            List<ProductDTO> productCatalog)
        {
            var recommendedIds = currentSnapshots
                .Where(s =>
                    string.Equals(s.MovementCategory.ToString(), "NON_MOVING", StringComparison.OrdinalIgnoreCase) ||
                    (string.Equals(s.MovementCategory.ToString(), "SLOW", StringComparison.OrdinalIgnoreCase)
                     && s.DaysInStock >= 30))
                .Select(s => s.ProductId)
                .Distinct()
                .ToHashSet();

            return productCatalog
                .Where(p => recommendedIds.Contains(p.Id))
                .Select(p => new ProductDTO
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    CategoryId = p.CategoryId,
                    UnitCost = p.UnitCost,
                    SellPrice = p.SellPrice
                })
                .ToList();
        }
    }
}