using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;

namespace CleanBrilliant.Domain.Control
{
    public class StockManager
    {
        private readonly IStockMapper stockMapper;

        public StockManager(IStockMapper stockMapper)
        {
            this.stockMapper = stockMapper;
        }

        public async Task<List<Stock>> ListStock()
        {
            var stocks = new List<Stock>();

            await using var reader = await stockMapper.GetAll();

            while (await reader.ReadAsync())
            {
                int productId = reader.GetInt32(0);
                int threshold = reader.GetInt32(1);

                var stock = new Stock(productId, threshold);
                stocks.Add(stock);
            }

            return stocks;
        }

        public async Task<Stock?> GetStock(int productId)
        {
            await using var reader = await stockMapper.GetByProductId(productId);

            if (await reader.ReadAsync())
            {
                int id = reader.GetInt32(0);
                int threshold = reader.GetInt32(1);

                return new Stock(id, threshold);
            }

            return null;
        }

        public async Task<bool> CreateStock(int productId, int lowStockThreshold)
        {
            return await stockMapper.Insert(productId, lowStockThreshold);
        }

        public async Task<bool> UpdateThreshold(int productId, int lowStockThreshold)
        {
            return await stockMapper.UpdateThreshold(productId, lowStockThreshold);
        }

        public async Task<bool> DeleteStock(int productId)
        {
            return await stockMapper.Delete(productId);
        }

        public async Task<List<Stock>> ListLowStock()
        {
            var allStocks = await ListStock();

            return allStocks
                .Where(s => s.IsLowStock())
                .ToList();
        }

        public async Task<int> GetCurrentQuantity(int productId)
        {
            var stock = await GetStock(productId);

            if (stock == null)
            {
                return 0;
            }

            return stock.GetCurrentQuantity();
        }

        public async Task<Dictionary<int, int>> GetAllCurrentStockLevel()
        {
            var allStocks = await ListStock();

            return allStocks.ToDictionary(
                s => s.GetProductID(),
                s => s.GetCurrentQuantity()
            );
        }
    }
}