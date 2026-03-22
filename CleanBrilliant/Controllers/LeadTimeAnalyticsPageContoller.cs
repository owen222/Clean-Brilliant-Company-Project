using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class LeadTimeAnalyticsPageController : Controller
    {
        [HttpGet("/lead-time-analytics")]
        public IActionResult Index()
        {
            return View();
        }
    }
}