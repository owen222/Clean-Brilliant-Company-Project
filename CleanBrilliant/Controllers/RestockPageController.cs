using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    public sealed class RestockPageController : Controller
    {
        [HttpGet("/restocks")]
        public IActionResult Index()
        {
            return View();
        }
    }
}