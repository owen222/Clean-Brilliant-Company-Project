using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class InventoryMovementAnalysisPageController : Controller
    {
        [HttpGet("/inventory-movement-analysis")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
