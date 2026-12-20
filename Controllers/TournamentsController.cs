using Microsoft.AspNetCore.Mvc;

namespace Clutchova.Controllers
{
    public class TournamentsController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
} 