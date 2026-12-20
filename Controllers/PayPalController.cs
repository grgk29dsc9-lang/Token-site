
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using System.Globalization;
using Clutchova.Services;
using Clutchova.Data;
using Clutchova.Models;

namespace Clutchova.Controllers
{
    [Authorize]
    public class PayPalController : Controller
    {
        private readonly PayPalService _payPalService;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public PayPalController(
            PayPalService payPalService,
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _payPalService = payPalService;
            _context = context;
            _environment = environment;
        }

        // TEST PAYPAL CONNECTION
        [HttpGet]
        public async Task<IActionResult> Test()
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            var token =
                await _payPalService.GetAccessTokenAsync();

            return Ok(new
            {
                success = true,
                environment = "Sandbox",
                authenticated = !string.IsNullOrEmpty(token)
            });
        }

        // CREATE PAYPAL ORDER
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateOrder(string plan)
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

            if (price <= 0m)
            {
                return BadRequest("Invalid membership.");
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var returnUrl = Url.Action(
                "Success",
                "PayPal",
                null,
                Request.Scheme)!;

            var cancelUrl = Url.Action(
                "Cancel",
                "PayPal",
                null,
                Request.Scheme)!;

            var order = await _payPalService.CreateOrderAsync(
                plan,
                price,
                returnUrl,
                cancelUrl);

            var membership = new Membership
            {
                UserId = userId,
                Plan = plan,
                Price = price,
                StartDate = DateTime.UtcNow,
                IsActive = false,
                PaymentStatus = "Pending",
                PaymentProvider = "PayPal",
                PaymentReference = order.OrderId,

                // Save the exact conversion used at checkout.
                PayPalAmountUsd = order.PriceUsd,
                ExchangeRateZarPerUsd = order.ExchangeRate,
                ExchangeRateDate = order.ExchangeRateDate
                    .ToDateTime(TimeOnly.MinValue)
            };

            _context.Memberships.Add(membership);

            await _context.SaveChangesAsync();

            return Redirect(order.ApprovalUrl);
        }

        // RETURN FROM PAYPAL
        [HttpGet]
        public async Task<IActionResult> Success(string token)
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(token))
            {
                return BadRequest("Missing PayPal order ID.");
            }

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m =>
                    m.PaymentReference == token &&
                    m.PaymentProvider == "PayPal" &&
                    m.UserId == userId);

            if (membership == null)
            {
                return NotFound();
            }

            if (membership.PaymentStatus == "Completed")
            {
                return RedirectToAction("Index", "Dashboard");
            }

            return View("Confirm", membership);
        }

        // CAPTURE AND VERIFY PAYMENT
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Capture(string orderId)
        {
            if (!_environment.IsDevelopment())
            {
                return NotFound();
            }

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(orderId))
            {
                return BadRequest("Missing PayPal order ID.");
            }

            var membership = await _context.Memberships
                .FirstOrDefaultAsync(m =>
                    m.PaymentReference == orderId &&
                    m.PaymentProvider == "PayPal" &&
                    m.UserId == userId);

            if (membership == null)
            {
                return NotFound();
            }

            if (membership.PaymentStatus == "Completed")
            {
                return RedirectToAction("Index", "Dashboard");
            }

            if (membership.PaymentStatus != "Pending")
            {
                return BadRequest("Invalid payment status.");
            }

            // Do not verify old orders that do not have
            // a saved exchange rate and USD amount.
            if (!membership.PayPalAmountUsd.HasValue ||
                !membership.ExchangeRateZarPerUsd.HasValue ||
                !membership.ExchangeRateDate.HasValue)
            {
                return BadRequest(
                    "This order does not have saved exchange-rate details. " +
                    "Please start a new checkout.");
            }

            try
            {
                var response =
                    await _payPalService.CaptureOrderAsync(orderId);

                using var json = JsonDocument.Parse(response);

                var root = json.RootElement;

                if (root.GetProperty("id").GetString() != orderId ||
                    root.GetProperty("status").GetString() != "COMPLETED")
                {
                    return BadRequest(
                        "Payment has not been completed.");
                }

                var units = root.GetProperty("purchase_units");

                if (units.GetArrayLength() != 1)
                {
                    return BadRequest(
                        "Unexpected purchase units.");
                }

                var captures = units[0]
                    .GetProperty("payments")
                    .GetProperty("captures");

                if (captures.GetArrayLength() != 1)
                {
                    return BadRequest(
                        "Unexpected payment captures.");
                }

                var capture = captures[0];

                var status = capture
                    .GetProperty("status").GetString();

                var amount = capture.GetProperty("amount");

                var currency = amount
                    .GetProperty("currency_code").GetString();

                var paidAmount = decimal.Parse(
                    amount.GetProperty("value").GetString()!,
                    CultureInfo.InvariantCulture);

                // Verify against the amount saved when
                // the PayPal order was originally created.
                var expectedAmount =
                    membership.PayPalAmountUsd.Value;

                if (status != "COMPLETED" ||
                    currency != "USD" ||
                    paidAmount != expectedAmount)
                {
                    return BadRequest(
                        "Payment verification failed.");
                }

                // ACTIVATE MEMBERSHIP ONLY AFTER VERIFICATION
                var now = DateTime.UtcNow;

                var updated = await _context.Memberships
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

                if (updated == 0)
                {
                    var alreadyCompleted =
                        await _context.Memberships.AnyAsync(m =>
                            m.Id == membership.Id &&
                            m.PaymentStatus == "Completed");

                    if (!alreadyCompleted)
                    {
                        return Conflict(
                            "Membership activation could not be confirmed.");
                    }
                }

                return RedirectToAction("Index", "Dashboard");
            }
            catch (Exception)
            {
                return StatusCode(500,
                    "Payment could not be verified. " +
                    "Please retry verification before paying again.");
            }
        }

        // CANCEL PAYMENT
        [HttpGet]
        public IActionResult Cancel()
        {
            return RedirectToAction("Index", "Home");
        }
    }
}
 