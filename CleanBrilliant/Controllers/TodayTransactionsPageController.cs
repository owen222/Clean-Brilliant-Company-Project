using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class TodayTransactionsPageController : Controller
    {
        [HttpGet("/today-transactions")]
        public IActionResult Index()
        {
            return View();
        }
    }
}