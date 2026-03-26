using CleanBrilliant.Domain.Control;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public class SupplierProductCreateRequest
    {
        public int SupplierID { get; set; }
        public int ProductID { get; set; }
        public int LeadTimeDays { get; set; }
        public decimal UnitCost { get; set; }
    }

    public class SupplierProductUpdateRequest
    {
        public int LeadTimeDays { get; set; }
        public decimal UnitCost { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    public class SupplierProductController : ControllerBase
    {
        private readonly SupplierProductManager _control;

        public SupplierProductController(SupplierProductManager control)
        {
            _control = control;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var results = await _control.ListSupplierProducts();
            return Ok(results);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var sp = await _control.GetSupplierProductDetail(id);
            if (sp == null)
                return NotFound(new { message = $"SupplierProduct with ID {id} not found" });

            return Ok(new
            {
                supplierProductID = sp.GetSupplierProductId(),
                supplierID = sp.GetSupplierId(),
                productID = sp.GetProductId(),
                leadTimeDays = sp.GetLeadTimeDays(),
                unitCost = sp.GetUnitCost()
            });
        }

        [HttpGet("bysupplier/{supplierID:int}")]
        public async Task<IActionResult> GetBySupplier([FromRoute] int supplierID)
        {
            var results = await _control.ListSupplierProductsBySupplier(supplierID);
            var mapped = results.Select(sp => new
            {
                supplierProductID = sp.GetSupplierProductId(),
                supplierID = sp.GetSupplierId(),
                productID = sp.GetProductId(),
                leadTimeDays = sp.GetLeadTimeDays(),
                unitCost = sp.GetUnitCost()
            });
            return Ok(mapped);
        }

        [HttpGet("byproduct/{productID:int}")]
        public async Task<IActionResult> GetByProduct([FromRoute] int productID)
        {
            var supplierIDs = await _control.ListSupplierIDsForProduct(productID);
            var result = supplierIDs.Select(id => new { supplier_id = id });
            return Ok(result);
        }

        [HttpGet("avgLeadTime/{productID:int}")]
        public async Task<IActionResult> GetAverageLeadTime([FromRoute] int productID)
        {
            var links = await _control.ListSupplierIDsForProduct(productID);
            if (links.Count == 0)
                return NotFound(new { message = $"No supplier-product mappings found for product #{productID}." });

            var avg = await _control.GetAverageLeadTime(productID);
            return Ok(new { productID, averageLeadTimeDays = avg });
        }

        [HttpGet("singleSource/{productID:int}")]
        public async Task<IActionResult> HasSingleSource([FromRoute] int productID)
        {
            var links = await _control.ListSupplierIDsForProduct(productID);
            if (links.Count == 0)
                return NotFound(new { message = $"No supplier-product mappings found for product #{productID}." });

            var result = await _control.HasSingleSource(productID);
            return Ok(new { productID, hasSingleSource = result });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SupplierProductCreateRequest request)
        {
            try
            {
                var newId = await _control.CreateSupplierProduct(
                    request.SupplierID, request.ProductID, request.LeadTimeDays, request.UnitCost);

                var created = await _control.GetSupplierProductDetail(newId);
                return CreatedAtAction(nameof(GetById), new { id = newId }, new
                {
                    supplierProductID = created!.GetSupplierProductId(),
                    supplierID = created.GetSupplierId(),
                    productID = created.GetProductId(),
                    leadTimeDays = created.GetLeadTimeDays(),
                    unitCost = created.GetUnitCost()
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] SupplierProductUpdateRequest request)
        {
            var success = await _control.UpdateSupplierProduct(id, request.LeadTimeDays, request.UnitCost);
            if (!success)
                return NotFound(new { message = $"SupplierProduct with ID {id} not found" });

            return Ok(new { success = true });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var success = await _control.RemoveSupplierProduct(id);
            if (!success)
                return NotFound(new { message = $"SupplierProduct with ID {id} not found" });

            return NoContent();
        }
    }
}
