using CleanBrilliant.Domain.Control;
using Microsoft.AspNetCore.Mvc;
using CleanBrilliant.DTO;

namespace CleanBrilliant.Controllers
{
    [Route("api/restocks")]
    public sealed class RestockController : Controller
    {
        private readonly RestockManager _control;

        public RestockController(RestockManager control)
        {
            _control = control;
        }

        // GET api/restocks
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var restockOrders = await _control.ViewRestockOrders();

            return Ok(restockOrders);
        }



        // POST api/restocks/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] RestockOrderDTO dto)
        {
            if (dto is null) return BadRequest("Missing body.");
            if (dto.SupplierId <= 0 || dto.ProductId <= 0 || dto.Quantity <= 0)
                return BadRequest("Invalid supplier/product/quantity.");

            await _control.CreateRestockOrder(
                supplierID: dto.SupplierId,
                productID: dto.ProductId,
                qty: dto.Quantity,
                expectedDelivery: dto.ExpectedDelivery
            );

            return Ok(new { success = true });
        }

        // POST api/restocks/delete/123
        [HttpDelete("delete/{restockOrderId:int}")]
        public async Task<IActionResult> Delete([FromRoute] int restockOrderId)
        {
            if (restockOrderId <= 0) return BadRequest("Invalid restockOrderId.");

            await _control.DeleteRestockOrder(restockOrderId);
            return Ok(new { success = true });
        }

        // POST api/restocks/submit/123
        [HttpPost("submit/{restockOrderId:int}")]
        public async Task<IActionResult> Submit([FromRoute] int restockOrderId)
        {
            if (restockOrderId <= 0) return BadRequest("Invalid restockOrderId.");

            await _control.SubmitRestockOrder(restockOrderId);
            return Ok(new { success = true });
        }

        // POST api/restocks/inbound/record
        [HttpPost("inbound/record")]
        public async Task<IActionResult> RecordInbound([FromBody] RecordInboundDto dto)
        {
            if (dto is null) return BadRequest("Missing body.");
            if (dto.SupplierId <= 0 || dto.RestockOrderId <= 0 || dto.ProductId <= 0 || dto.Quantity <= 0)
                return BadRequest("Invalid ids / quantity.");
            if (string.IsNullOrWhiteSpace(dto.SourcePostalCode))
                return BadRequest("SourcePostalCode is required.");

            await _control.RecordInboundReceipt(
                supplierID: dto.SupplierId,
                restockOrderID: dto.RestockOrderId,
                productID: dto.ProductId,
                source: dto.SourcePostalCode,
                quantity: dto.Quantity,
                expiry: dto.ExpiryDate
            );

            return Ok(new { success = true });
        }


        // GET api/restocks/inbound/info?supplierId=10
        [HttpGet("inbound/info")]
        public async Task<IActionResult> GetInboundInfo([FromQuery] int supplierId)
        {
            if (supplierId <= 0) return BadRequest("Invalid supplierId.");

            var rows = await _control.GetInBoundInformation(supplierId);
            return Ok(rows);
        }

        // GET api/restocks/supplier/10/timeline
        [HttpGet("supplier/{supplierId:int}/timeline")]
        public async Task<IActionResult> SupplierTimeline([FromRoute] int supplierId)
        {
            if (supplierId <= 0) return BadRequest("Invalid supplierId.");

            var rows = await _control.ListSupplierDeliveryTimeline(supplierId);

            // Convert Tuple -> shape that serializes nicely
            var payload = rows.Select(x => new
            {
                productId = x.Item1,
                expectedDate = x.Item2,
                actualDate = x.Item3
            });

            return Ok(payload);
        }
    }

}