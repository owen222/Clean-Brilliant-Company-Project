using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class SupplierPageController : Controller
    {
        [HttpGet("/suppliers")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
