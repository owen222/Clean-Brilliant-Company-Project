using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public class ExecutiveDashboardPageController : Controller
    {
        [HttpGet("/executive-dashboard")]
        public IActionResult Index()
        {
            return View();
        }
    }
}