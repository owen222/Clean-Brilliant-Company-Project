using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class TransactionPageController : Controller
    {
        [HttpGet("/daily-transaction-report")]
        public IActionResult Index()
        {
            return View();
        }
    }
}