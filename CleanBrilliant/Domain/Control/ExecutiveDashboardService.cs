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
        private readonly ProductManager _productManager;
        private readonly IKpiConfigurationMapper _kpiConfigurationMapper;

        public ExecutiveDashboardService(
            AppDbContext db,
            StockManager stockManager,
            ProductManager productManager,
            IKpiConfigurationMapper kpiConfigurationMapper)
        {
            _db = db;
            _stockManager = stockManager;
            _productManager = productManager;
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

            var productCatalog = await _productManager.ListProductCatalog();
            var productNameMap = productCatalog.ToDictionary(p => p.Id, p => p.Name);

            var snapshots = await _db.InventoryMovementSnapshots
                .Where(s => s.PeriodStart <= DateOnly.FromDateTime(end) && s.PeriodEnd >= DateOnly.FromDateTime(start))
                .ToListAsync();

            List<ProductRankingEntryDto> BuildRankings(
                string category,
                IEnumerable<InventoryMovementSnapshot> source)
            {
                return source
                    .Take(topN)
                    .Select(s => new ProductRankingEntryDto
                    {
                        ProductId = s.ProductId,
                        ProductName = productNameMap.TryGetValue(s.ProductId, out var name)
                            ? name
                            : $"Product {s.ProductId}",
                        TotalOutboundQty = s.TotalOutboundQty,
                        SalesVelocity = (float)s.SalesVelocity,
                        DaysInStock = s.DaysInStock,
                        MovementCategory = category
                    })
                    .ToList();
            }

            var fast = BuildRankings(
                "FAST",
                snapshots.Where(s => s.MovementCategory.ToString() == "FAST")
                         .OrderByDescending(s => s.SalesVelocity)
                         .ThenByDescending(s => s.TotalOutboundQty));

            var slow = BuildRankings(
                "SLOW",
                snapshots.Where(s => s.MovementCategory.ToString() == "SLOW")
                         .OrderBy(s => s.SalesVelocity)
                         .ThenByDescending(s => s.DaysInStock));

            var nonMoving = BuildRankings(
                "NON_MOVING",
                snapshots.Where(s => s.MovementCategory.ToString() == "NON_MOVING")
                         .OrderByDescending(s => s.DaysInStock)
                         .ThenBy(s => s.SalesVelocity));

            var clearanceRecommendations = await GetClearanceRecommendations(start, end);

            if (!string.IsNullOrWhiteSpace(movementCategory))
            {
                if (movementCategory == "FAST")
                {
                    slow = new List<ProductRankingEntryDto>();
                    nonMoving = new List<ProductRankingEntryDto>();
                }
                else if (movementCategory == "SLOW")
                {
                    fast = new List<ProductRankingEntryDto>();
                    nonMoving = new List<ProductRankingEntryDto>();
                }
                else if (movementCategory == "NON_MOVING")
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

        private async Task<List<ProductDTO>> GetClearanceRecommendations(DateTime start, DateTime end)
        {
            var snapshots = await _db.InventoryMovementSnapshots
                .Where(s => s.PeriodStart <= DateOnly.FromDateTime(end) && s.PeriodEnd >= DateOnly.FromDateTime(start))
                .ToListAsync();

            var productCatalog = await _productManager.ListProductCatalog();

            var recommendedIds = snapshots
                .Where(s => s.MovementCategory.ToString() == "NON_MOVING"
                         || (s.MovementCategory.ToString() == "SLOW" && s.DaysInStock >= 30))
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