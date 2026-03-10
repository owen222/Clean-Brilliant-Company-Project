using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    // public class StockManager : IStockQuery, IStockCommand
    public class StockManager
    {
        private readonly IStockMapper stockMapper;

        public StockManager(IStockMapper stockMapper)
        {
            this.stockMapper = stockMapper;
        }

        private async Task<List<Stock>> ListStock()
        {
            var list = new List<Stock>();
            var ds = await stockMapper.GetAll();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    // For each threshold record, fetch the full entity with batches/defects
                    var stock = await GetStock(Convert.ToInt32(row["product_id"]));
                    if (stock != null) list.Add(stock);
                }
            }
            return list;
        }

        private async Task<Stock?> GetStock(int productId)
        {
            var ds = await stockMapper.GetByProductId(productId);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) return null;

            // Map base threshold data
            var stock = MapRowToStock(ds.Tables[0].Rows[0]);

            // Fetch and set Batches
            var dsBatches = await stockMapper.GetBatchesByProductId(productId);
            stock.SetBatches(MapDsToBatches(dsBatches));

            // Fetch and set Defects
            var dsDefects = await stockMapper.GetDefectsByProductId(productId);
            stock.SetDefects(MapDsToDefects(dsDefects));

            return stock;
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
            return stock?.GetCurrentQuantity() ?? 0;
        }

        public async Task SetLowStockThreshold(int productId, int threshold)
        {
            await stockMapper.UpdateThreshold(productId, threshold);
        }

        public async Task<int> GetLowStockThreshold(int productId)
        {
            var stock = await GetStock(productId);
            return stock?.GetLowStockThreshold() ?? 0;
        }

        public async Task<int> AddBatch(int productId, ProductBatch batch)
        {
            // Returns new SerialBatchID from the database
            return await stockMapper.InsertBatch(
                productId,  
                batch.GetManufacturingDate(), 
                batch.GetExpiryDate(),
                batch.GetReceivedDate(),
                batch.GetQuantity()
            );
        }

        public async Task UpdateBatch(int serialBatchId, ProductBatch updatedBatch)
        {
            await stockMapper.UpdateBatch(serialBatchId, updatedBatch.GetQuantity());
        }

        public async Task RemoveBatch(int serialBatchId)
        {
            await stockMapper.DeleteBatch(serialBatchId);
        }

        public async Task DeductStock(int productId, int quantity) 
        {
            var stock = await GetStock(productId);
            if (stock == null) return;

            // FIFO: Sort by ReceivedDate to sell oldest first
            var fifoBatches = stock.GetBatches()
                .OrderBy(b => b.GetReceivedDate())
                .ToList();

            int remainingToSell = quantity;

            foreach (var batch in fifoBatches)
            {
                if (remainingToSell <= 0) break;

                int currentBatchQty = batch.GetQuantity();

                // Check if current batch has enough quantity to cover remainingToSell
                if (currentBatchQty > 0)
                {
                    int takeFromThisBatch = Math.Min(currentBatchQty, remainingToSell);
                    int newQuantity = currentBatchQty - takeFromThisBatch;

                    // Update the actual batch quantity in the DB
                    await stockMapper.UpdateBatch(batch.GetSerialBatchID(), newQuantity);

                    remainingToSell -= takeFromThisBatch;
                }
            }
        }








        public async Task<Dictionary<int, int>> GetAllCurrentStockLevel()
        {
            var allStocks = await ListStock();
            return allStocks.ToDictionary(
                s => s.GetProductID(),
                s => s.GetCurrentQuantity()
            );
        }








        public async Task<List<StockDTO>> ListStockDTOs()
        {
            var stocks = await ListStock();
            return stocks.Select(MapToDTO).ToList();
        }

        public async Task<StockDTO?> GetStockDTO(int productId)
        {
            var stock = await GetStock(productId);
            return stock == null ? null : MapToDTO(stock);
        }

        private StockDTO MapToDTO(Stock stock)
        {
            return new StockDTO
            {
                ProductId = stock.GetProductID(),
                LowStockThreshold = stock.GetLowStockThreshold(),
                CurrentQuantity = stock.GetCurrentQuantity(), 
                IsLowStock = stock.IsLowStock()
            };
        }

        public async Task<bool> UpdateThreshold(int productId, int threshold) => await stockMapper.UpdateThreshold(productId, threshold);
        public async Task<bool> DeleteStock(int productId) => await stockMapper.Delete(productId);









        private Stock MapRowToStock(DataRow row)
        {
            return new Stock(
                productId: Convert.ToInt32(row["product_id"]),
                lowStockThreshold: Convert.ToInt32(row["low_stock_threshold"])
            );
        }

        private List<ProductBatch> MapDsToBatches(DataSet ds)
        {
            var list = new List<ProductBatch>();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(new ProductBatch(
                        Convert.ToInt32(row["serial_batch_id"]),
                        Convert.ToInt32(row["product_id"]),
                        Convert.ToDateTime(row["manufacturing_date"]),
                        Convert.ToDateTime(row["expiry_date"]),
                        Convert.ToDateTime(row["received_date"]),
                        Convert.ToInt32(row["quantity"])
                    ));
                }
            }
            return list;
        }

        private List<DefectItem> MapDsToDefects(DataSet ds)
        {
            var list = new List<DefectItem>();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(new DefectItem(
                        Convert.ToInt32(row["serial_number_id"]),
                        Convert.ToInt32(row["product_id"]),
                        Convert.ToInt32(row["product_batch_id"]),
                        Convert.ToDecimal(row["repricing"])
                    ));
                }
            }
            return list;
        }
    }
}