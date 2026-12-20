using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Clutchova.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult ChooseLogin()
        {
            return View();
        }

        [HttpGet]
        public IActionResult ChooseRegister()
        {
            return View();
        }

        [Authorize]
        public IActionResult RedirectDashboard()
        {
            if (User.IsInRole("Admin"))
            {
                return RedirectToAction("Index", "Admin");
            }

            if (User.IsInRole("Coach"))
            {
                return RedirectToAction("Dashboard", "Coach");
            }

            if (User.IsInRole("Player"))
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return RedirectToAction("Index", "Home");
        }
    }
} 