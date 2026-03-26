using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/products")]
    public class ProductController : ControllerBase
    {
        private readonly ProductManager _control;

        public ProductController(ProductManager control)
        {
            _control = control;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var products = await _control.ListProductCatalog();
            return Ok(products);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            try
            {
                var product = await _control.GetProduct(id);
                return Ok(new
                {
                    productId = product.GetProductId(),
                    name = product.GetName(),
                    description = product.GetDescription(),
                    categoryId = product.GetCategoryId(),
                    volume = product.GetVolume(),
                    weight = product.GetWeight(),
                    ingredients = product.GetIngredients(),
                    unitCost = product.GetUnitCost(),
                    sellPrice = product.GetSellPrice()
                    // toxicPercentage = product.GetToxicPercentage()
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = $"Product with ID {id} not found" });
            }
        }

        [HttpGet("category/{categoryId:int}")]
        public async Task<IActionResult> GetByCategory([FromRoute] int categoryId)
        {
            var products = await _control.ListProductsByCategory(categoryId);
            var result = products.Select(p => new
            {
                productId = p.GetProductId(),
                name = p.GetName(),
                description = p.GetDescription(),
                categoryId = p.GetCategoryId(),
                volume = p.GetVolume(),
                weight = p.GetWeight(),
                ingredients = p.GetIngredients(),
                unitCost = p.GetUnitCost(),
                sellPrice = p.GetSellPrice()
                // toxicPercentage = p.GetToxicPercentage()
            });

            return Ok(result);
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return BadRequest(new { message = "Keyword is required" });

            var products = await _control.SearchProducts(keyword);
            var result = products.Select(p => new
            {
                productId = p.GetProductId(),
                name = p.GetName(),
                description = p.GetDescription(),
                categoryId = p.GetCategoryId(),
                volume = p.GetVolume(),
                weight = p.GetWeight(),
                ingredients = p.GetIngredients(),
                unitCost = p.GetUnitCost(),
                sellPrice = p.GetSellPrice()
                // toxicPercentage = p.GetToxicPercentage()
            });

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ProductDTO dto)
        {
            var product = new Product(
                productId: 0, // Will be assigned by database
                name: dto.Name,
                description: dto.Description,
                categoryId: dto.CategoryId,
                volume: dto.Volume,
                weight: dto.Weight,
                ingredients: dto.Ingredients,
                unitCost: dto.UnitCost,
                sellPrice: dto.SellPrice
                // toxicPercentage: dto.ToxicPercentage
            );

            var newProductId = await _control.CreateProduct(product);
            
            return Ok(new { success = true, productId = newProductId });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] ProductDTO dto)
        {
            try
            {
                var product = new Product(
                    productId: id,
                    name: dto.Name,
                    description: dto.Description,
                    categoryId: dto.CategoryId,
                    volume: dto.Volume,
                    weight: dto.Weight,
                    ingredients: dto.Ingredients,
                    unitCost: dto.UnitCost,
                    sellPrice: dto.SellPrice
                    // toxicPercentage: dto.ToxicPercentage
                );

                await _control.UpdateProduct(product);
                return Ok(new { success = true });
            }
            catch (InvalidOperationException)
            {
                return NotFound(new { success = false, message = $"Product with ID {id} not found" });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            try
            {
                await _control.DeleteProduct(id);
                return Ok(new { success = true });
            }
            catch (InvalidOperationException)
            {
                return NotFound(new { success = false, message = $"Product with ID {id} not found" });
            }
        }

        // [HttpPatch("{id:int}/toxic-percentage")]
        // public async Task<IActionResult> UpdateToxicPercentage([FromRoute] int id, [FromBody] float toxicPercentage)
        // {
        //     try
        //     {
        //         await _control.UpdateProductToxicPercentage(id, toxicPercentage);
        //         return Ok(new { success = true });
        //     }
        //     catch (InvalidOperationException)
        //     {
        //         return NotFound(new { success = false, message = $"Product with ID {id} not found" });
        //     }
        // }
    }
}
