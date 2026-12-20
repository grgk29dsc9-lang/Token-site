using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Clutchova.Data;
using Clutchova.Models;
using Clutchova.Services;

namespace Clutchova.Controllers
{
    [Authorize]
    public class PaystackController : Controller
    {
        private readonly PaystackService _paystackService;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public PaystackController(
            PaystackService paystackService,
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            IWebHostEnvironment environment)
        {
            _paystackService = paystackService;
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Initialize(string plan)
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            decimal price = plan switch
            {
                "Grinder" => 79m,
                "Elite" => 149m,
                "Champion" => 299m,
                _ => 0m
            };

            if (price == 0m)
            {
                return BadRequest("Invalid membership.");
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null ||
                string.IsNullOrWhiteSpace(user.Email))
            {
                return Unauthorized();
            }

            var reference =
                $"CLUTCHOVA-{Guid.NewGuid():N}";

            var callbackUrl = Url.Action(
                "Callback",
                "Paystack",
                null,
                Request.Scheme)!;

            var membership = new Membership
            {
                UserId = user.Id,
                Plan = plan,
                Price = price,
                StartDate = DateTime.UtcNow,
                IsActive = false,
                PaymentStatus = "Pending",
                PaymentProvider = "Paystack",
                PaymentReference = reference
            };

            _context.Memberships.Add(membership);

            await _context.SaveChangesAsync();

            try
            {
                var checkoutUrl =
                    await _paystackService.InitializePaymentAsync(
                        user.Email,
                        price,
                        reference,
                        callbackUrl);

                return Redirect(checkoutUrl);
            }
            catch (Exception ex)
            {
                return StatusCode(502,
                    $"Paystack error: {ex.Message}");
            } 
        }

        [HttpGet]
        public async Task<IActionResult> Callback(string reference)
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(reference))
            {
                return BadRequest("Missing payment reference.");
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m =>
                    m.PaymentReference == reference &&
                    m.PaymentProvider == "Paystack" &&
                    m.UserId == userId);

            if (membership == null)
            {
                return NotFound();
            }

            if (membership.PaymentStatus == "Completed")
            {
                return RedirectToAction("Index", "Dashboard");
            }

            try
            {
                var verified =
                    await _paystackService.VerifyPaymentAsync(
                        reference,
                        membership.Price);

                if (!verified)
                {
                    return BadRequest(
                        "Payment has not been verified.");
                }

                var now = DateTime.UtcNow;

                await _context.Memberships
                    .Where(m =>
                        m.Id == membership.Id &&
                        m.PaymentStatus == "Pending")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            m => m.PaymentStatus, "Completed")
                        .SetProperty(
                            m => m.IsActive, true)
                        .SetProperty(
                            m => m.StartDate, now)
                        .SetProperty(
                            m => m.ExpiryDate,
                            (DateTime?)now.AddDays(30)));

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception)
            {
                return StatusCode(500,
                    "Payment verification failed. " +
                    "Retry verification before paying again.");
            }
        }
    }
} 