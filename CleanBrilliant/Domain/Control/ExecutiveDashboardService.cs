using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;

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
            DateTime? endDate)
        {
            var start = startDate.HasValue
                ? DateTime.SpecifyKind(startDate.Value.Date, DateTimeKind.Utc)
                : DateTime.UtcNow.Date.AddDays(-30);

            var endExclusive = endDate.HasValue
                ? DateTime.SpecifyKind(endDate.Value.Date.AddDays(1), DateTimeKind.Utc)
                : DateTime.UtcNow.Date.AddDays(1);

            var filteredTransactions = _db.Transactions
                .Where(t => t.Timestamp >= start && t.Timestamp < endExclusive);

            var totalTransactions = await filteredTransactions.CountAsync();

            var totalOutboundQuantity = await filteredTransactions
                .Where(t => t.QuantityChange < 0)
                .SumAsync(t => (int?)(-t.QuantityChange)) ?? 0;

            var totalInboundQuantity = await filteredTransactions
                .Where(t => t.QuantityChange > 0)
                .SumAsync(t => (int?)t.QuantityChange) ?? 0;

            var stocks = await _stockManager.ListStock();

            var stockoutCount = stocks.Count(s => s.CurrentQuantity == 0);
            var lowStockCount = stocks.Count(s => s.IsLowStock && s.CurrentQuantity > 0);

            var productCatalog = await _productManager.ListProductCatalog();

            var unitCostByProductId = productCatalog
                .ToDictionary(p => p.Id, p => p.UnitCost);

            decimal currentInventoryValue = 0m;

            foreach (var stock in stocks)
            {
                if (unitCostByProductId.TryGetValue(stock.ProductId, out var unitCost))
                {
                    currentInventoryValue += stock.CurrentQuantity * unitCost;
                }
            }

            var activeKpis = await _kpiConfigurationMapper.GetActiveAsync();

            return new ExecutiveDashboardResponseDto
            {
                Summary = new DashboardSummaryDto
                {
                    PeriodStart = start,
                    PeriodEnd = endExclusive.AddTicks(-1),
                    TotalTransactions = totalTransactions,
                    StockoutCount = stockoutCount,
                    LowStockCount = lowStockCount,
                    TotalOutboundQuantity = totalOutboundQuantity,
                    TotalInboundQuantity = totalInboundQuantity,
                    CurrentInventoryValue = decimal.Round(currentInventoryValue, 2)
                },
                ActiveKpis = activeKpis
            };
        }
    }
}