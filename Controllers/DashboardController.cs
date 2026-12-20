using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Clutchova.Data;

namespace Clutchova.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(
            ApplicationDbContext context)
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
                .ThenByDescending(m => m.ExpiryDate)
                .FirstOrDefaultAsync();

            return View(membership);
        }
    }
} 