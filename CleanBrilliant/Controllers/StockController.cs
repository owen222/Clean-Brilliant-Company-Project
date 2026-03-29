using CleanBrilliant.Domain.Control;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/stocks")]
    public class StockController : ControllerBase
    {
        private readonly StockManager _control;

        public StockController(StockManager stockManager)
        {
            _control = stockManager;
        }

        // GET /api/stocks
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var stocks = await _control.ListStock();

            var payload = stocks.Select(s => new
            {
                productId = s.ProductId,
                threshold = s.LowStockThreshold,
                quantity = s.CurrentQuantity,
                isLowStock = s.IsLowStock,
                defectCount = s.DefectCount
            });

            return Ok(payload);
        }

        // GET /api/stocks/low-stocks
        [HttpGet("low-stocks")]
        public async Task<IActionResult> ListLowStock()
        {
            var lowStocks = await _control.ListLowStock();

            var payload = lowStocks.Select(s => new
            {
                productId = s.ProductId,
                threshold = s.LowStockThreshold,
                quantity = s.CurrentQuantity
            });

            return Ok(payload);
        }

        // POST /api/stocks/{productId}/threshold/set?threshold=10
        [HttpPost("{productId}/threshold/set")]
        public async Task<IActionResult> SetLowStockThreshold([FromRoute] int productId, [FromQuery] int threshold)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            if (threshold < 0)
                return BadRequest("Invalid threshold.");

            await _control.SetLowStockThreshold(productId, threshold);

            return Ok(new { success = true });
        }

        // GET /api/stocks/{productId}/batches
        [HttpGet("{productId}/batches")]
        public async Task<IActionResult> GetBatches([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            var batches = await _control.GetBatches(productId);

            var payload = batches.Select(b => new
            {
                serialBatchId = b.SerialBatchId,
                productId = b.ProductId,
                manufacturingDate = b.ManufacturingDate,
                expiryDate = b.ExpiryDate,
                receivedDate = b.ReceivedDate,
                quantity = b.Quantity
            });

            return Ok(payload);
        }

        // POST /api/stocks/deduct?productId=1&quantity=10&isDefect=false
        [HttpPost("deduct")]
        public async Task<IActionResult> DeductStock(
            [FromQuery] int productId,
            [FromQuery] int quantity,
            [FromQuery] bool isDefect = false)
        {
            if (productId <= 0 || quantity <= 0)
                return BadRequest("Invalid productId or quantity.");

            await _control.DeductStock(productId, quantity, isDefect);

            return Ok(new { success = true });
        }

        // DELETE /api/stocks/{productId}/batches/expired
        [HttpDelete("{productId}/batches/expired")]
        public async Task<IActionResult> ClearExpiredBatches([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            await _control.ClearExpiredBatches(productId);

            return Ok(new { success = true });
        }

        // GET /api/stocks/batches/expiring-soon
        [HttpGet("batches/expiring-soon")]
        public async Task<IActionResult> GetExpiringSoonBatches()
        {
            var batches = await _control.GetExpiringSoonBatches();

            var payload = batches.Select(b => new
            {
                serialBatchId = b.SerialBatchId,
                productId     = b.ProductId,
                expiryDate    = b.ExpiryDate,
                quantity      = b.Quantity
            });

            return Ok(payload);
        }

        // GET /api/stocks/defects
        [HttpGet("defects")]
        public async Task<IActionResult> GetDefectItems()
        {
            var defects = await _control.GetDefectItems();

            var payload = defects.Select(d => new
            {
                serialNumberId = d.SerialNumberId,
                productId = d.ProductId,
                productBatchId = d.ProductBatchId,
                repricing = d.Reprice
            });
            
            return Ok(payload);
        }
    }
}