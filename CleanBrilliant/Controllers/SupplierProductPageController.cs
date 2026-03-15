using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class SupplierProductPageController : Controller
    {
        [HttpGet("/supplierproducts")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
