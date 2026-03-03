using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;

namespace CleanBrilliant.Data.Gateways
{
    public sealed class RestockGateway : IRestockGateway
    {
        private readonly AppDbContext _db;

        public RestockGateway(AppDbContext db)
        {
            _db = db;
        }

        // Restock Orders
        public async Task<IReadOnlyList<RestockOrder>> GetAllRestockOrdersAsync()
        {
            return await _db.RestockOrders
                .AsNoTracking()
                .OrderByDescending(x => x.OrderDate)
                .ToListAsync();
        }

        public async Task<RestockOrder?> GetRestockOrderByIdAsync(int restockOrderId)
        {
            return await _db.RestockOrders
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.RestockOrderId == restockOrderId);
        }

        public async Task<IReadOnlyList<RestockOrder>> GetRestockOrdersBySupplierAsync(int supplierId)
        {
            return await _db.RestockOrders
                .AsNoTracking()
                .Where(x => x.SupplierId == supplierId)
                .OrderByDescending(x => x.OrderDate)
                .ToListAsync();
        }

        public async Task<int> CreateRestockOrderAsync(RestockOrder order)
        {
            _db.RestockOrders.Add(order);
            await _db.SaveChangesAsync();
            return order.RestockOrderId;
        }

        public async Task<bool> UpdateRestockOrderStatusAsync(int restockOrderId, RestockOrderStatus status)
        {
            
            var affected = await _db.RestockOrders
                .Where(x => x.RestockOrderId == restockOrderId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status));

            return affected == 1;
        }

        public async Task<bool> DeleteRestockOrderAsync(int restockOrderId)
        {
            var affected = await _db.RestockOrders
                .Where(x => x.RestockOrderId == restockOrderId)
                .ExecuteDeleteAsync();

            return affected == 1;
        }

        // Inbound Stock
        public async Task<int> CreateInboundStockAsync(InboundStock inbound)
        {
            _db.InboundStocks.Add(inbound);
            await _db.SaveChangesAsync();
            return inbound.InboundStockId;
        }

        public async Task<IReadOnlyList<InboundStock>> GetInboundStockBySupplierAsync(int supplierId)
        {
            return await _db.InboundStocks
                .AsNoTracking()
                .Where(x => x.SupplierId == supplierId)
                .OrderByDescending(x => x.ArrivalDate)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<InboundStock>> GetInboundStockByRestockOrderIdAsync(int restockOrderId)
        {
            return await _db.InboundStocks
                .AsNoTracking()
                .Where(x => x.RestockOrderId == restockOrderId)
                .OrderByDescending(x => x.ArrivalDate)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<InboundStock>> GetInboundStockBySupplierAndProductAsync(int supplierId, int productId)
        {
            return await _db.InboundStocks
                .AsNoTracking()
                .Where(x => x.SupplierId == supplierId && x.ProductId == productId)
                .OrderByDescending(x => x.ArrivalDate)
                .ToListAsync();
        }
    }
}
