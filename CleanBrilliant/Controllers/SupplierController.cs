using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using CleanBrilliant.DTO;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/supplier")]
    public class SupplierController : ControllerBase
    {
        private readonly SupplierManager _control;

        public SupplierController(SupplierManager control)
        {
            _control = control;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var suppliers = await _control.ListSuppliers();
            var result = suppliers.Select(s => new
            {
                supplierID = s.GetSupplierId(),
                name = s.GetName(),
                contactInfo = s.GetContactInfo(),
                countryCode = s.GetCountryCode(),
                postalCode = s.GetPostalCode(),
                category = s.GetCategory().ToString()
            });
            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var supplier = await _control.GetSupplierByID(id);
            if (supplier == null)
                return NotFound(new { message = $"Supplier with ID {id} not found" });

            return Ok(new
            {
                supplierID = supplier.GetSupplierId(),
                name = supplier.GetName(),
                contactInfo = supplier.GetContactInfo(),
                countryCode = supplier.GetCountryCode(),
                postalCode = supplier.GetPostalCode(),
                category = supplier.GetCategory().ToString()
            });
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest(new { message = "Keyword is required" });

            var suppliers = await _control.SearchSupplier(keyword);
            var result = suppliers.Select(s => new
            {
                supplierID = s.GetSupplierId(),
                name = s.GetName(),
                contactInfo = s.GetContactInfo(),
                countryCode = s.GetCountryCode(),
                postalCode = s.GetPostalCode(),
                category = s.GetCategory().ToString()
            });
            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] SupplierRequestDTO dto)
        {
            if (!Enum.TryParse<SupplierCategory>(dto.Category, ignoreCase: true, out var category))
                return BadRequest(new { message = $"Invalid category: {dto.Category}" });

            if (await _control.SupplierNameExists(dto.Name))
                return Conflict(new { message = $"A supplier with the name '{dto.Name}' already exists." });

            if (await _control.SupplierContactInfoExists(dto.ContactInfo))
                return Conflict(new { message = $"A supplier with the contact info '{dto.ContactInfo}' already exists." });

            var newId = await _control.CreateSupplier(dto.Name, dto.ContactInfo, dto.CountryCode, dto.PostalCode, category);

            var created = await _control.GetSupplierByID(newId);
            return CreatedAtAction(nameof(GetById), new { id = newId }, new
            {
                supplierID = created!.GetSupplierId(),
                name = created.GetName(),
                contactInfo = created.GetContactInfo(),
                countryCode = created.GetCountryCode(),
                postalCode = created.GetPostalCode(),
                category = created.GetCategory().ToString()
            });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] SupplierRequestDTO dto)
        {
            if (!Enum.TryParse<SupplierCategory>(dto.Category, ignoreCase: true, out var category))
                return BadRequest(new { message = $"Invalid category: {dto.Category}" });

            if (await _control.SupplierNameExists(dto.Name, excludeId: id))
                return Conflict(new { message = $"A supplier with the name '{dto.Name}' already exists." });

            if (await _control.SupplierContactInfoExists(dto.ContactInfo, excludeId: id))
                return Conflict(new { message = $"A supplier with the contact info '{dto.ContactInfo}' already exists." });

            var success = await _control.UpdateSupplier(id, dto.Name, dto.ContactInfo, dto.CountryCode, dto.PostalCode, category);
            if (!success)
                return NotFound(new { message = $"Supplier with ID {id} not found" });

            return Ok(new { success = true });
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            try
            {
                var success = await _control.RemoveSupplier(id);
                if (!success)
                    return NotFound(new { message = $"Supplier with ID {id} not found" });

                return NoContent();
            }
            catch (PostgresException ex) when (ex.SqlState == "23503")
            {
                var table = ex.ConstraintName switch
                {
                    "fk_supplier"                                => "supplier-product mappings",
                    string c when c.Contains("supplier_product") => "supplier-product mappings",
                    string c when c.Contains("restock_order")    => "restock orders",
                    string c when c.Contains("inbound_stock")    => "inbound stock records",
                    string c when c.Contains("supplier_scoring") => "supplier scoring records",
                    _                                            => $"related records (constraint: {ex.ConstraintName})"
                };
                return Conflict(new { message = $"Cannot delete supplier {id} — it is still referenced by {table}. Remove those records first." });
            }
        }
    }
}
