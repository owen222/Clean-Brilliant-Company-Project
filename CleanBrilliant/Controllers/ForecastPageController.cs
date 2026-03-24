using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class ForecastPageController : Controller
    {
        [HttpGet("/forecast")]
        public IActionResult Index()
        {
            return View();
        }
    }
}