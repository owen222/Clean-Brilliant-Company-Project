using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using Microsoft.AspNetCore.Mvc;
using System.Data;

namespace CleanBrilliant.Stub.Controllers
{
    [Area("Stub")]
    [ApiController]
    [Route("api/stub")]
    public class ReturnItemController : ControllerBase
    {
        private readonly IStockCommand _stockCommand;
        private readonly IStockMapper _stockMapper;
        private static readonly Random _rng = new();

        public ReturnItemController(IStockCommand stockCommand, IStockMapper stockMapper)
        {
            _stockCommand = stockCommand;
            _stockMapper = stockMapper;
        }

        // POST /api/stub/return-item
        [HttpPost("return-item")]
        public async Task<IActionResult> ReturnItem()
        {
            var ds = await _stockMapper.GetAllBatches();

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return BadRequest("No product batches available to assign a defect to.");

            var rows = ds.Tables[0].Rows;
            var row = rows[_rng.Next(rows.Count)];

            int productId = Convert.ToInt32(row["product_id"]);
            int batchId = Convert.ToInt32(row["serial_batch_id"]);
            int qty = _rng.Next(1, 4);
            decimal repricing = Math.Round((decimal)(_rng.NextDouble() * 9.0 + 0.5), 2);

            var success = await _stockCommand.ReturnStock(batchId, qty, repricing);

            if (!success)
                return StatusCode(500, "Failed to return stock.");

            return Ok(new
            {
                success = true,
                productId,
                batchId,
                qty,
                repricing
            });
        }
    }
}
