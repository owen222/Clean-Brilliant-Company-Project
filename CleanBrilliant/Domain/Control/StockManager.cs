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

        public async Task<List<Stock>> ListStock()
        {
            var list = new List<Stock>();
            var ds = await stockMapper.GetAll();

            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    var stock = await GetStock(Convert.ToInt32(row["product_id"]));
                    if (stock != null) list.Add(stock);
                }
            }
            return list;
        }

        public async Task<Stock?> GetStock(int productId)
        {
            var ds = await stockMapper.GetByProductId(productId);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0) {
                return null;
            }

            // Map base data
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

        public async Task<List<ProductBatch>> GetBatches(int productId)
        {
            var ds = await stockMapper.GetBatchesByProductId(productId);

            return MapDsToBatches(ds);
        }

        public async Task<int> AddBatch(int productId, ProductBatch batch)
        {
            return await stockMapper.InsertBatch(
                productId,  
                batch.GetManufacturingDate(), 
                batch.GetExpiryDate(),
                batch.GetReceivedDate(),
                batch.GetQuantity() //hello
            );
        }

        public async Task<bool> UpdateBatch(int serialBatchId, ProductBatch updatedBatch)
        {
            return await stockMapper.UpdateBatch(
                serialBatchId,
                updatedBatch.GetManufacturingDate(),
                updatedBatch.GetExpiryDate(),
                updatedBatch.GetReceivedDate(),
                updatedBatch.GetQuantity()
            );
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
                    await stockMapper.UpdateBatch(
                    batch.GetSerialBatchID(),
                    batch.GetManufacturingDate(),
                    batch.GetExpiryDate(),
                    batch.GetReceivedDate(),
                    newQuantity
                );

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

        public async Task<int> GetProductCurrentStockLevel(int productId)
        {
            var stock = await GetStock(productId);
            return stock?.GetCurrentQuantity() ?? 0;
        }

        public async Task<Dictionary<int, int>> GetAllStockLevelThreshold()
        {
            var allStocks = await ListStock();
            return allStocks.ToDictionary(
                s => s.GetProductID(),
                s => s.GetLowStockThreshold()
            );
        }

        public async Task<Dictionary<int, int>> GetAllLowStockLevel()
        {
            var allStocks = await ListStock();
            return allStocks
                .Where(s => s.IsLowStock())
                .ToDictionary(
                    s => s.GetProductID(),
                    s => s.GetCurrentQuantity()
                );
        }

        public async Task<List<DefectItemDTO>> GetDefectItems()
        {
            var ds = await stockMapper.GetAllDefects();
            return MapDsToDefects(ds)
                .Select(d => new DefectItemDTO
                {
                    SerialNumberId = d.GetSerialNumberID(),
                    ProductId = d.GetProductID(),
                    ProductBatchId = d.GetProductBatchID(),
                    Reprice = d.GetRepricing()
                })
                .ToList();
        }

        public async Task<bool> CreateDefect(int productId, int batchId, decimal reprice)
        {
            return await stockMapper.InsertDefect(productId, batchId, reprice);
        }

        public async Task<bool> ReturnStock(int serialBatchId, int qty, decimal reprice)
        {
            var ds = await stockMapper.GetBatchById(serialBatchId);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return false;

            var row = ds.Tables[0].Rows[0];

            var batch = new ProductBatch(
                Convert.ToInt32(row["serial_batch_id"]),
                Convert.ToInt32(row["product_id"]),
                Convert.ToDateTime(row["manufacturing_date"]),
                Convert.ToDateTime(row["expiry_date"]),
                Convert.ToDateTime(row["received_date"]),
                Convert.ToInt32(row["quantity"])
            );

            var updatedQty = batch.GetQuantity() + qty;

            var updated = await stockMapper.UpdateBatch(
                serialBatchId,
                batch.GetManufacturingDate(),
                batch.GetExpiryDate(),
                batch.GetReceivedDate(),
                updatedQty
            );

            if (!updated)
                return false;

            // If repriced, also track as defect/returned item
            if (reprice > 0)
            {
                var defectCreated = await stockMapper.InsertDefect(
                    batch.GetProductID(),
                    serialBatchId,
                    reprice
                );

                if (!defectCreated)
                    return false;
            }

            return true;
        }



        
        public async Task<int> RecordInboundRestock(int productId, DateTime manufacturingDate, DateTime expiryDate, int quantity)
        {
            return await stockMapper.InsertBatch(
                productId,
                manufacturingDate,
                expiryDate,
                DateTime.UtcNow,
                quantity
            );
        }

        public async Task<List<ProductBatchDTO>> RequestQuantity(int productId, int quantity)
        {
            var stock = await GetStock(productId);
            var allocations = new List<ProductBatchDTO>();

            if (stock == null || quantity <= 0)
                return allocations;

            var fifoBatches = stock.GetBatches()
                .OrderBy(b => b.GetExpiryDate())
                .ThenBy(b => b.GetReceivedDate())
                .ToList();

            var remaining = quantity;

            foreach (var batch in fifoBatches)
            {
                if (remaining <= 0) break;
                if (batch.GetQuantity() <= 0) continue;

                var allocated = Math.Min(batch.GetQuantity(), remaining);

                allocations.Add(new ProductBatchDTO
                {
                    SerialBatchId = batch.GetSerialBatchID(),
                    Quantity = allocated
                });

                remaining -= allocated;
            }

            return allocations;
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