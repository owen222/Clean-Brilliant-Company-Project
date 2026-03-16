using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class ProductPageController : Controller
    {
        [HttpGet("/products")]
        public IActionResult Index()
        {
            return View();
        }
    }
}