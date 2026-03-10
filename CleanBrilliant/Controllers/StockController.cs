using CleanBrilliant.Domain.Control;
using CleanBrilliant.DTO;
using CleanBrilliant.Domain.Entity;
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
            return Ok(stocks);
        }

        // GET /api/stocks/{productId}
        [HttpGet("{productId:int}")]
        public async Task<IActionResult> GetById([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            var stock = await _control.GetStock(productId);

            if (stock == null)
                return NotFound();

            return Ok(stock);
        }

        // GET /api/stocks/low-stocks
        [HttpGet("low-stocks")]
        public async Task<IActionResult> ListLowStock()
        {
            var lowStocks = await _control.ListLowStock();
            return Ok(lowStocks);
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

        // GET /api/stocks/level
        [HttpGet("level")]
        public async Task<IActionResult> GetAllCurrentStockLevel()
        {
            var levels = await _control.GetAllCurrentStockLevel();

            return Ok(levels);
        }

        // GET /api/stocks/level/{productId}
        [HttpGet("level/{productId:int}")]
        public async Task<IActionResult> GetProductCurrentStockLevel([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            var quantity = await _control.GetProductCurrentStockLevel(productId);

            return Ok(new
            {
                productId,
                quantity
            });
        }

        // GET /api/stocks/batches/{productId}
        [HttpGet("batches/{productId:int}")]
        public async Task<IActionResult> GetBatches([FromRoute] int productId)
        {
            if (productId <= 0)
                return BadRequest("Invalid productId.");

            var batches = await _control.GetBatches(productId);

            return Ok(batches);
        }

        // POST /api/stocks/{productId}/batches/add
        [HttpPost("{productId}/batches/add")]
        public async Task<IActionResult> AddBatch([FromRoute] int productId, [FromBody] ProductBatchDTO dto)
        {
            if (dto == null)
                return BadRequest("Missing request body.");

            if (dto.Quantity <= 0)
                return BadRequest("Invalid quantity.");

            var batch = new ProductBatch(
                0,
                productId,
                dto.ManufacturingDate,
                dto.ExpiryDate,
                dto.ReceivedDate,
                dto.Quantity
            );

            var newBatchId = await _control.AddBatch(productId, batch);

            return Ok(new
            {
                success = true,
                batchId = newBatchId
            });
        }

        // PUT /api/stocks/{productId}/batches/update
        [HttpPut("{productId}/batches/update")]
        public async Task<IActionResult> UpdateBatch([FromRoute] int productId, [FromBody] ProductBatchDTO dto)
        {
            if (dto == null)
                return BadRequest("Missing body.");

            if (dto.SerialBatchId <= 0)
                return BadRequest("Invalid serialBatchId.");

            var updatedBatch = new ProductBatch(
                0,
                productId,
                dto.ManufacturingDate,
                dto.ExpiryDate,
                dto.ReceivedDate,
                dto.Quantity
            );

            await _control.UpdateBatch(dto.SerialBatchId, updatedBatch);

            return Ok(new { success = true });
        }

        // DELETE /api/stocks/{productId}/batches/delete/{serialBatchId}
        [HttpDelete("{productId}/batches/delete/{serialBatchId:int}")]
        public async Task<IActionResult> DeleteBatch([FromRoute] int productId, [FromRoute] int serialBatchId)
        {
            if (serialBatchId <= 0)
                return BadRequest("Invalid serialBatchId.");

            await _control.RemoveBatch(serialBatchId);

            return Ok(new { success = true });
        }

        // POST /api/stocks/deduct?productId=1&quantity=10
        [HttpPost("deduct")]
        public async Task<IActionResult> DeductStock(
            [FromQuery] int productId,
            [FromQuery] int quantity)
        {
            if (productId <= 0 || quantity <= 0)
                return BadRequest("Invalid productId or quantity.");

            await _control.DeductStock(productId, quantity);

            return Ok(new { success = true });
        }

        // GET /api/stocks/defects
        [HttpGet("defects")]
        public async Task<IActionResult> GetDefectItems()
        {
            var defects = await _control.GetDefectItems();
            return Ok(defects);
        }

        // POST /api/stocks/defects/create
        [HttpPost("defects/create")]
        public async Task<IActionResult> CreateDefect([FromBody] DefectItemDTO dto)
        {
            if (dto == null)
                return BadRequest("Missing request body.");

            if (dto.ProductId <= 0 || dto.ProductBatchId <= 0)
                return BadRequest("Invalid productId or batchId.");

            await _control.CreateDefect(
                dto.ProductId,
                dto.ProductBatchId,
                dto.Reprice
            );

            return Ok(new { success = true });
        }
    }
}