using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/restocks")]
    public sealed class RestockController : ControllerBase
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

            var payload = restockOrders.Select(order =>
            {
                var statusInfo = order.GetOrderStatusInfo();
                var receiptInfo = order.GetOrderReceiptInfo();
                var timeline = order.GetDeliveryTimelineInfo();
                return new
                {
                    restockOrderId = order.GetRestockOrderId(),
                    orderDate = statusInfo.OrderDate,
                    expectedDeliveryDate = timeline.ExpectedDeliveryDate,
                    status = statusInfo.Status.ToString(),
                    quantity = receiptInfo.OrderedQuantity,
                    supplierId = receiptInfo.SupplierId,
                    productId = receiptInfo.ProductId
                };
            });

            return Ok(payload);
        }

        [HttpGet("submitted")]
        public async Task<IActionResult> GetSubmittedOrders()
        {
            var restockOrders = await _control.ViewRestockOrders();

            var payload = restockOrders
                .Where(x => x.GetOrderStatusInfo().Status == RestockOrderStatus.SUBMITTED)
                .Select(order =>
                {
                    var receiptInfo = order.GetOrderReceiptInfo();
                    return new
                    {
                        restockOrderId = order.GetRestockOrderId(),
                        supplierId = receiptInfo.SupplierId,
                        productId = receiptInfo.ProductId,
                        quantity = receiptInfo.OrderedQuantity
                    };
                });

            return Ok(payload);
        }

        // POST api/restocks/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] RestockOrderDTO dto)
        {
            if (dto is null)
                return BadRequest("Missing body.");

            if (dto.SupplierId <= 0 || dto.ProductId <= 0 || dto.Quantity <= 0)
                return BadRequest("Invalid supplier/product/quantity.");

            try
            {
                await _control.CreateRestockOrder(
                    supplierID: dto.SupplierId,
                    productID: dto.ProductId,
                    qty: dto.Quantity,
                    expectedDelivery: dto.ExpectedDelivery
                );

                return Ok(new { success = true });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // PUT api/restocks/update/123
        [HttpPut("update/{restockOrderId:int}")]
        public async Task<IActionResult> Update([FromRoute] int restockOrderId, [FromBody] UpdateRestockOrderDTO dto)
        {
            if (dto is null)
                return BadRequest("Missing body.");

            if (dto.SupplierId <= 0 || dto.ProductId <= 0 || dto.Quantity <= 0)
                return BadRequest("Invalid supplier/product/quantity.");

            try
            {
                await _control.UpdateRestockOrder(
                    restockOrderID:  restockOrderId,
                    supplierID:      dto.SupplierId,
                    productID:       dto.ProductId,
                    qty:             dto.Quantity,
                    expectedDelivery: dto.ExpectedDelivery
                );

                return Ok(new { success = true });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // DELETE api/restocks/delete/123
        [HttpDelete("delete/{restockOrderId:int}")]
        public async Task<IActionResult> Delete([FromRoute] int restockOrderId)
        {
            if (restockOrderId <= 0)
                return BadRequest("Invalid restockOrderId.");

            await _control.DeleteRestockOrder(restockOrderId);
            return Ok(new { success = true });
        }

        // POST api/restocks/submit/123
        [HttpPost("submit/{restockOrderId:int}")]
        public async Task<IActionResult> Submit([FromRoute] int restockOrderId)
        {
            if (restockOrderId <= 0)
                return BadRequest("Invalid restockOrderId.");

            await _control.SubmitRestockOrder(restockOrderId);
            return Ok(new { success = true });
        }

        // GET api/restocks/inbound
        [HttpGet("inbound")]
        public async Task<IActionResult> GetInbound()
        {
            var inboundReceipts = await _control.ViewinboundReceipts();

            var payload = inboundReceipts.Select(inbound =>
            {
                var details = inbound.GetInboundReceiptDetails();
                var stockEntry = inbound.GetProductStockEntry();
                return new
                {
                    restockOrderId = details.RestockOrderId,
                    supplierId = details.SupplierId,
                    productId = stockEntry.ProductId,
                    sourcePostalCode = details.SourcePostalCode,
                    quantity = stockEntry.Quantity,
                    arrivalDate = inbound.GetArrivalDate(),
                    expiryDate = details.ExpiryDate,
                    manufacturingDate = details.ManufacturingDate
                };
            });

            return Ok(payload);
        }

        // POST api/restocks/inbound/record
        [HttpPost("inbound/record")]
        public async Task<IActionResult> RecordInbound([FromBody] RecordInboundDto dto)
        {
            if (dto is null)
                return BadRequest("Missing body.");

            if (dto.RestockOrderId <= 0 || dto.Quantity <= 0)
                return BadRequest("Invalid ids / quantity.");

            if (string.IsNullOrWhiteSpace(dto.SourcePostalCode))
                return BadRequest("SourcePostalCode is required.");

            try
            {
                await _control.RecordInboundReceipt(
                    restockOrderID:    dto.RestockOrderId,
                    source:            dto.SourcePostalCode,
                    quantity:          dto.Quantity,
                    expiry:            dto.ExpiryDate,
                    manufacturingDate: dto.ManufacturingDate
                );


                return Ok(new { success = true });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(ex.Message);
            }
        }

        // GET api/restocks/inbound/info?supplierId=10
        [HttpGet("inbound/info")]
        public async Task<IActionResult> GetInboundInfo([FromQuery] int supplierId)
        {
            if (supplierId <= 0)
                return BadRequest("Invalid supplierId.");

            var rows = await _control.GetInBoundInformation(supplierId);
            return Ok(rows);
        }
    }
}
