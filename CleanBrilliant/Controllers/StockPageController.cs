using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class StockPageController : Controller
    {
        [HttpGet("/stocks")]
        public IActionResult Index()
        {
            return View();
        }
    }
}