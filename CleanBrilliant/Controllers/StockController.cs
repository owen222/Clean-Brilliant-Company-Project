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
        private readonly StockManager stockManager;

        public StockController(StockManager stockManager)
        {
            this.stockManager = stockManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var stocks = await stockManager.ListStockDTOs();
            return Ok(stocks);
        }

        [HttpGet("{productId}")]
        public async Task<IActionResult> GetById(int productId)
        {
            var stock = await stockManager.GetStockDTO(productId);
            if (stock == null) return NotFound();
            return Ok(stock);
        }

        [HttpPut("{productId}/threshold")]
        public async Task<IActionResult> UpdateThreshold(int productId, [FromQuery] int val)
        {
            var result = await stockManager.UpdateThreshold(productId, val);
            return Ok(new { success = true, message = "Threshold Updated" });
        }

        [HttpDelete("{productId}")]
        public async Task<IActionResult> Delete(int productId)
        {
            var result = await stockManager.DeleteStock(productId);
            if (!result) return NotFound();
            return Ok(new { success = true, message = "Deleted" });
        }


        [HttpPost("{productId}/batches")]
        public async Task<IActionResult> AddBatch(int productId, [FromBody] ProductBatch batch)
        {
            var newId = await stockManager.AddBatch(productId, batch);
            return Ok(new { success = true, batchId = newId, message = "New product batch created successfully." });
        }

        [HttpPost("{productId}/deduct")]
        public async Task<IActionResult> DeductStock(int productId, [FromQuery] int qty)
        {
            await stockManager.DeductStock(productId, qty);
            return Ok(new { success = true, message = $"Deducted {qty} units." });
        }
    }
}