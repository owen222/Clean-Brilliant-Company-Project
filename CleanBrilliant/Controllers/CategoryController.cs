using CleanBrilliant.Domain.Control;
using CleanBrilliant.DTO;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/categories")]
    public class CategoryController : ControllerBase
    {
        private readonly CategoryManager _control;

        public CategoryController(CategoryManager control)
        {
            _control = control;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var categories = await _control.ListAllCategory();
            var result = categories.Select(c => new
            {
                categoryId = c.Id,
                name = c.Name,
                description = c.Description,
                activityStatus = c.ActivityStatus
            });

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            var category = await _control.GetCategoryById(id);
            if (category == null) return NotFound();

            return Ok(new
            {
                categoryId = category.CategoryId,
                name = category.Name,
                description = category.Description,
                activityStatus = category.ActivityStatus
            });
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CategoryChangeDTO dto)
        {
            var ok = await _control.CreateCategory(dto.Name, dto.Description);
            if (ok == 0) return BadRequest("Invalid category data.");
            return Ok(new { success = true });
        }

        [HttpPost("update/{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] CategoryChangeDTO dto)
        {
            var ok = await _control.UpdateCategoryName(id, dto.Name);
            ok = ok && await _control.UpdateCategoryDescription(id, dto.Description);

            if (!ok) return NotFound(new { success = false });

            return Ok(new { success = true });
        }

        [HttpPost("deactivate/{id:int}")]
        public async Task<IActionResult> Deactivate([FromRoute] int id)
        {
            var ok = await _control.DeactivateCategory(id);
            if (!ok) return NotFound(new { success = false });

            return Ok(new { success = true });
        }

        [HttpPost("activate/{id:int}")]
        public async Task<IActionResult> Activate([FromRoute] int id)
        {
            var ok = await _control.ActivateCategory(id);
            if (!ok) return NotFound(new { success = false });

            return Ok(new { success = true });
        }

        [HttpPost("delete/{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            var ok = await _control.DeleteCategory(id);
            if (!ok) return NotFound(new { success = false });

            return Ok(new { success = true });
        }
    }
}
