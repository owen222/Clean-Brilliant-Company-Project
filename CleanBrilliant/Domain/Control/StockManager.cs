using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Strategy;
using CleanBrilliant.DTO;
using CleanBrilliant.Stub;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    public class StockManager : IStockQuery, IStockCommand
    {
        private readonly IStockMapper stockMapper;
        private IStockDeductionStrategy _stockDeductionStrategy;
        private ITransaction _transaction;
        private readonly INotification _notification;
        private readonly IProductQuery _productQuery;

        public StockManager(IStockMapper stockMapper, ITransaction transaction, INotification notification, IProductQuery productQuery)
        {
            this.stockMapper = stockMapper;
            _stockDeductionStrategy = new FIFOStrategy();
            this._transaction = transaction;
            this._notification = notification;
            this._productQuery = productQuery;
        }

        public void SetDeductionStrategy(IStockDeductionStrategy strategy)
        {
            _stockDeductionStrategy = strategy;
        }

        public async Task<List<StockDTO>> ListStock()
        {
            var list = new List<StockDTO>();
            var ds = await stockMapper.GetAll();

            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    int threshold = Convert.ToInt32(row["low_stock_threshold"]);
                    int quantity = Convert.ToInt32(row["quantity"]);

                    list.Add(new StockDTO
                    {
                        ProductId = Convert.ToInt32(row["product_id"]),
                        LowStockThreshold = threshold,
                        CurrentQuantity = quantity,
                        IsLowStock = quantity <= threshold,
                        DefectCount = Convert.ToInt32(row["defect_count"])
                    });
                }
            }
            return list;
        }

        public async Task<StockDTO?> GetStock(int productId)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var stocks = await ListStock();
            return stocks.FirstOrDefault(s => s.ProductId == productId);
        }

        public async Task<List<StockDTO>> ListLowStock()
        {
            var stocks = await ListStock();
            return stocks.Where(s => s.IsLowStock).ToList();
        }

        public async Task SetLowStockThreshold(int productId, int threshold)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            await stockMapper.UpdateThreshold(productId, threshold);
        }

        public async Task<int> GetLowStockThreshold(int productId)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var stock = await GetStock(productId);
            return stock?.LowStockThreshold ?? 0;
        }

        public async Task<List<ProductBatchDTO>> GetBatches(int productId)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var ds = await stockMapper.GetBatchesByProductId(productId);

            return MapDsToBatches(ds)
                .Select(b => new ProductBatchDTO
                {
                    SerialBatchId = b.GetSerialBatchID(),
                    ProductId = b.GetProductID(),
                    ManufacturingDate = b.GetManufacturingDate(),
                    ExpiryDate = b.GetExpiryDate(),
                    ReceivedDate = b.GetReceivedDate(),
                    Quantity = b.GetQuantity()
                })
                .ToList();
        }

        public async Task<List<ProductBatchDTO>> GetExpiringSoonBatches(int daysAhead = 7)
        {
            var ds = await stockMapper.GetAllBatches();
            var cutoff = DateTime.UtcNow.AddDays(daysAhead);

            return MapDsToBatches(ds)
                .Where(b => b.GetExpiryDate() > DateTime.UtcNow && b.GetExpiryDate() <= cutoff)
                .Select(b => new ProductBatchDTO
                {
                    SerialBatchId     = b.GetSerialBatchID(),
                    ProductId         = b.GetProductID(),
                    ManufacturingDate = b.GetManufacturingDate(),
                    ExpiryDate        = b.GetExpiryDate(),
                    ReceivedDate      = b.GetReceivedDate(),
                    Quantity          = b.GetQuantity()
                })
                .ToList();
        }

        public async Task<int> AddBatch(int productId, ProductBatch batch)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            return await stockMapper.InsertBatch(
                productId,  
                batch.GetManufacturingDate(), 
                batch.GetExpiryDate(),
                batch.GetReceivedDate(),
                batch.GetQuantity()
            );
        }

        public async Task<bool> UpdateBatch(int serialBatchId, ProductBatch updatedBatch)
        {
            return await stockMapper.UpdateBatch(
                serialBatchId,
                updatedBatch.GetManufacturingDate(),
                updatedBatch.GetExpiryDate(),
                updatedBatch.GetReceivedDate(),
                updatedBatch.GetQuantity() //hello
            );
        }

        public async Task RemoveBatch(int serialBatchId)
        {
            await stockMapper.DeleteBatch(serialBatchId);
        }

        public async Task DeductStock(int productId, int quantity, bool isDefect = false, string reason = "")
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            _stockDeductionStrategy = isDefect
                ? new DefectStrategy()
                : new FIFOStrategy();

            var stock = await GetStockEntity(productId);

            if (stock == null)
                return;

            // Strategy decides which batches to deduct
            var defects    = GetAllDefects(stock);
            var deductions = _stockDeductionStrategy.DeductStock(stock, quantity, defects);

            foreach (var (serialBatchId, deductQty) in deductions)
            {
                var batch = stock.GetBatches()
                                .First(b => b.GetSerialBatchID() == serialBatchId);

                int newQuantity = batch.GetQuantity() - deductQty;

                if (newQuantity <= 0)
                {
                    await stockMapper.DeleteDefectsByBatchId(serialBatchId);
                    await stockMapper.DeleteBatch(serialBatchId);
                }
                else
                {
                    if (isDefect)
                    {
                        int defectCount = batch.GetDefectItems().Count;
                        int defectsToRemove = Math.Min(deductQty, defectCount);
                        if (defectsToRemove > 0)
                            await stockMapper.DeleteDefectsByBatchIdWithLimit(serialBatchId, defectsToRemove);
                    }

                    await stockMapper.UpdateBatch(
                        serialBatchId,
                        batch.GetManufacturingDate(),
                        batch.GetExpiryDate(),
                        batch.GetReceivedDate(),
                        newQuantity
                    );

                    await this._transaction.CreateTransaction(
                        productId, 
                        quantity, 
                        await GetProductCurrentStockLevel(productId),"SALE");

                    // Notify if stock has dropped below threshold
                    await NotifyIfLowStock(productId);    
                }
            }
        }



        public async Task<Dictionary<int, int>> GetAllCurrentStockLevel()
        {
            var stocks = await ListStock();
            return stocks.ToDictionary(
                s => s.ProductId,
                s => s.CurrentQuantity
            );
        }

        public async Task<int> GetProductCurrentStockLevel(int productId)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var stock = await GetStock(productId);
            return stock?.CurrentQuantity ?? 0;
        }

        public async Task<Dictionary<int, int>> GetAllStockLevelThreshold()
        {
            var allStocks = await ListStock();
            return allStocks.ToDictionary(
                s => s.ProductId,
                s => s.LowStockThreshold
            );
        }

        public async Task<Dictionary<int, int>> GetAllLowStockLevel()
        {
            var allStocks = await ListStock();
            return allStocks.ToDictionary(
                s => s.ProductId,
                s => s.LowStockThreshold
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

        public async Task RemoveDefectsByBatch(int serialBatchId)
        {
            await stockMapper.DeleteDefectsByBatchId(serialBatchId);
        }

        public async Task<bool> CreateDefect(int productId, int batchId, decimal reprice)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            return await stockMapper.InsertDefect(productId, batchId, reprice);
        }

        public async Task<bool> DeductBatch(int serialBatchId, int quantity)
        {
            var ds = await stockMapper.GetBatchById(serialBatchId);
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return false;

            var row = ds.Tables[0].Rows[0];
            int currentQty = Convert.ToInt32(row["quantity"]);

            if (quantity > currentQty)
                return false;

            return await stockMapper.UpdateBatch(
                serialBatchId,
                Convert.ToDateTime(row["manufacturing_date"]),
                Convert.ToDateTime(row["expiry_date"]),
                Convert.ToDateTime(row["received_date"]),
                currentQty - quantity
            );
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
            await this._transaction.CreateTransaction(
                Convert.ToInt32(row["product_id"]), 
                1, 
                await GetProductCurrentStockLevel(Convert.ToInt32(row["product_id"])), 
                "REFUND");

            return true;
        }



        
        public async Task<int> RecordInboundRestock(int productId, DateTime manufacturingDate, DateTime expiryDate, int quantity)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

           var newBatchId = await stockMapper.InsertBatch(
                productId,
                manufacturingDate,
                expiryDate,
                DateTime.UtcNow,
                quantity
            );

            await this._transaction.CreateTransaction(
                productId,
                quantity,
                await GetProductCurrentStockLevel(productId),
                "RESTOCK"
            );

            return newBatchId;
        }

        public async Task ClearExpiredBatches(int productId)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var stock = await GetStockEntity(productId);
            if (stock == null) return;

            var expiredBatches = stock.GetBatches()
                .Where(b => b.GetExpiryDate() <= DateTime.UtcNow)
                .ToList();

            foreach (var batch in expiredBatches)
            {
                await stockMapper.DeleteDefectsByBatchId(batch.GetSerialBatchID());
                await stockMapper.DeleteBatch(batch.GetSerialBatchID());
            }

            await NotifyIfExpiringSoon(productId);
        }

        public async Task<List<ProductBatchDTO>> RequestQuantity(int productId, int quantity)
        {
            if (!await _productQuery.ProductExists(productId))
                throw new ArgumentException("Product not found");

            var stock = await GetStockEntity(productId);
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

            if (allocations.Count > 0)
                await DeductStock(productId, quantity);

            return allocations;
        }

        private async Task NotifyIfLowStock(int productId)
        {
            var stock = await GetStock(productId);
            if (stock == null || !stock.IsLowStock) return;

            await _notification.PostEvent(new NotificationEventDTO
            {
                EventType = "LOW_STOCK",
                UserId    = 0,
                Message   = $"Product {productId} has dropped below the low stock threshold. Current quantity: {stock.CurrentQuantity}, Threshold: {stock.LowStockThreshold}.",
                Metadata  = new Dictionary<string, string>
                {
                    { "productId",  productId.ToString() },
                    { "quantity",   stock.CurrentQuantity.ToString() },
                    { "threshold",  stock.LowStockThreshold.ToString() }
                }
            });
        }

        private async Task NotifyIfExpiringSoon(int productId)
        {
            var stock = await GetStockEntity(productId);
            if (stock == null) return;

            var expiringSoon = stock.GetBatches()
                .Where(b => b.GetExpiryDate() > DateTime.UtcNow &&
                            b.GetExpiryDate() <= DateTime.UtcNow.AddDays(7))
                .ToList();

            foreach (var batch in expiringSoon)
            {
                await _notification.PostEvent(new NotificationEventDTO
                {
                    EventType = "EXPIRING_SOON",
                    UserId    = 0,
                    Message   = $"Product {productId} has a batch (ID: {batch.GetSerialBatchID()}) expiring on {batch.GetExpiryDate():yyyy-MM-dd}. Quantity: {batch.GetQuantity()}.",
                    Metadata  = new Dictionary<string, string>
                    {
                        { "productId",   productId.ToString() },
                        { "batchId",     batch.GetSerialBatchID().ToString() },
                        { "expiryDate",  batch.GetExpiryDate().ToString("yyyy-MM-dd") },
                        { "quantity",    batch.GetQuantity().ToString() }
                    }
                });
            }
        }

        
         private async Task<Stock?> GetStockEntity(int productId)
        {
            var ds = await stockMapper.GetByProductId(productId);
 
            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return null;
 
            var stock = MapRowToStock(ds.Tables[0].Rows[0]);
 
            // Load batches
            var dsBatches = await stockMapper.GetBatchesByProductId(productId);
            var batches   = MapDsToBatches(dsBatches);
 
            // Load all defects for this product
            var dsDefects = await stockMapper.GetDefectsByProductId(productId);
            var defects   = MapDsToDefects(dsDefects);
 
            foreach (var batch in batches)
            {
                var batchDefects = defects
                    .Where(d => d.GetProductBatchID() == batch.GetSerialBatchID())
                    .ToList();
 
                batch.SetDefectItems(batchDefects);
            }
 
            stock.SetBatches(batches);
            return stock;
        }

        private IEnumerable<DefectItem> GetAllDefects(Stock stock)
        {
            return stock.GetBatches().SelectMany(b => b.GetDefectItems());
        }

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
