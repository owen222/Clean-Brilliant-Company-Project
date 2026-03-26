using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using Microsoft.AspNetCore.Mvc;
using CleanBrilliant.DTO;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/restocks")]
    public sealed class RestockController : ControllerBase
    {
        private readonly RestockManager _control;
        private readonly SupplierScoringManager _scoringManager;

        public RestockController(RestockManager control, SupplierScoringManager scoringManager)
        {
            _control = control;
            _scoringManager = scoringManager;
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
                    expiryDate = details.ExpiryDate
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

                // Retrieve the supplierId from the restock order to trigger score generation
                var restockOrders = await _control.ViewRestockOrders();
                var restockOrder = restockOrders.FirstOrDefault(o => o.GetRestockOrderId() == dto.RestockOrderId);
                if (restockOrder != null)
                {
                    int supplierId = restockOrder.GetOrderReceiptInfo().SupplierId;
                    // try { _scoringManager.GenerateScore(supplierId); } catch { /* scoring non-critical */ } // shouldn't be called here
                }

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

        // GET api/restocks/supplier/10/timeline
        [HttpGet("supplier/{supplierId:int}/timeline")]
        public async Task<IActionResult> SupplierTimeline([FromRoute] int supplierId)
        {
            if (supplierId <= 0)
                return BadRequest("Invalid supplierId.");

            var rows = await _control.ListSupplierDeliveryTimeline(supplierId);

            var payload = rows.Select(x => new
            {
                productId = x.Item1,
                expectedDate = x.Item2,
                actualDate = x.Item3 == DateOnly.MinValue ? (DateOnly?)null : x.Item3
            });

            return Ok(payload);
        }
    }
}
