using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Clutchova.Data;

namespace Clutchova.Controllers
{
    public class GuidesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GuidesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var now = DateTime.UtcNow;

            var membership = await _context.Memberships
                .Where(m =>
                    m.UserId == userId &&
                    m.IsActive &&
                    m.PaymentStatus == "Completed" &&
                    m.ExpiryDate > now)
                .OrderByDescending(m => m.Price)
                .FirstOrDefaultAsync();

            ViewBag.Plan = membership?.Plan ?? "Non-Member"; 

            return View();
        }
    }
} 