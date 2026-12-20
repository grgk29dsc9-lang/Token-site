using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Clutchova.Models;

namespace Clutchova.Controllers
{
    [Authorize]
    public class MembershipController : Controller
    {
        public IActionResult Checkout(string plan)
        {
            decimal price;

            switch (plan)
            {
                case "Grinder":
                    price = 79m;
                    break;

                case "Elite":
                    price = 149m;
                    break;

                case "Champion":
                    price = 299m;
                    break;

                default:
                    return RedirectToAction("Index", "Home");
            }

            var membership = new Membership
            {
                Plan = plan,
                Price = price,
                IsActive = false,
                PaymentStatus = "Pending" 
            }; 

            return View(membership);
        }
    }
} 