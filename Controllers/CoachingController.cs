using Microsoft.AspNetCore.Mvc;

namespace Clutchova.Controllers
{
    public class CoachingController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
} 