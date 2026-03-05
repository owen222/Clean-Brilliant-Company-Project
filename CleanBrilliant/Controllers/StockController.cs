using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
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
            var stocks = await stockManager.ListStock();
            return Ok(stocks);
        }

        [HttpGet("{productId}")]
        public async Task<IActionResult> GetById(int productId)
        {
            var stock = await stockManager.GetStock(productId);
            if (stock == null)
                return NotFound();

            return Ok(stock);
        }

        // [HttpPost]
        // public async Task<IActionResult> Create(int productId, int threshold)
        // {
        //     var result = await stockManager.CreateStock(productId, threshold);

        //     if (!result)
        //         return BadRequest();

        //     return Ok("Stock created");
        // }

        [HttpPut("{productId}")]
        public async Task<IActionResult> UpdateThreshold(int productId, int threshold)
        {
            var result = await stockManager.UpdateThreshold(productId, threshold);

            if (!result)
                return NotFound();

            return Ok("Updated");
        }

        [HttpDelete("{productId}")]
        public async Task<IActionResult> Delete(int productId)
        {
            var result = await stockManager.DeleteStock(productId);

            if (!result)
                return NotFound();

            return Ok("Deleted");
        }
    }
}