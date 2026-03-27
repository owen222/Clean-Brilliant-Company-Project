using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class CategoryPageController : Controller
    {
        [HttpGet("/categories")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
