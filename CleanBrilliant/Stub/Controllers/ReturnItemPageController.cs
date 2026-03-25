using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Stub.Controllers
{
    [Area("Stub")]
    public sealed class ReturnItemPageController : Controller
    {
        [HttpGet("/return-items")]
        public IActionResult Index()
        {
            return View();
        }
    }
}
