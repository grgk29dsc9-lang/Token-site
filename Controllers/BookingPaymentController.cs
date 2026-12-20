using System.Globalization;
using System.Text.Json;
using Clutchova.Data;
using Clutchova.Models;
using Clutchova.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    [Authorize(Roles = "Player")]
    public class BookingPaymentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly PaystackService _paystackService;
        private readonly PayPalService _payPalService;

        public BookingPaymentController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            PaystackService paystackService,
            PayPalService payPalService)
        {
            _context = context;
            _userManager = userManager;
            _paystackService = paystackService;
            _payPalService = payPalService;
        }

        // ==========================================
        // LOAD AND VALIDATE BOOKING
        // ==========================================

        private async Task<Booking?> GetPayableBooking(int bookingId)
        {
            var userId = _userManager.GetUserId(User);

            return await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == bookingId &&
                    b.PlayerId == userId &&
                    b.Status == "Accepted" &&
                    b.PaymentStatus != "Paid");
        }

        // ==========================================
        // CALCULATE CLUTCHOVA COMMISSION
        // ==========================================

        private static void SetCommission(Payment payment)
        {
            var bookingAmount = payment.BookingAmountZar;

            var commission = Math.Round(
                bookingAmount * 0.15m,
                2,
                MidpointRounding.AwayFromZero);

            var ownerShare = Math.Round(
                bookingAmount * 0.075m,
                2,
                MidpointRounding.AwayFromZero);

            // Ensures both shares add up exactly
            // to the platform commission.
            var partnerShare = commission - ownerShare;

            var coachEarnings = bookingAmount - commission;

            payment.PlatformCommissionZar = commission;
            payment.OwnerShareZar = ownerShare;
            payment.PartnerShareZar = partnerShare;
            payment.CoachEarningsZar = coachEarnings;
        }

        // ==========================================
        // PAYSTACK CHECKOUT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Paystack(int bookingId)
        {
            var booking = await GetPayableBooking(bookingId);

            if (booking == null)
            {
                TempData["Error"] =
                    "This booking is not available for payment.";

                return RedirectToAction("MyBookings", "Booking");
            }

            var user = await _userManager.GetUserAsync(User);

            if (user == null || string.IsNullOrWhiteSpace(user.Email))
            {
                TempData["Error"] =
                    "Your account needs a valid email address.";

                return RedirectToAction("MyBookings", "Booking");
            }

            // Prevent a second checkout while another
            // payment attempt is still pending.
            var pendingPayment = await _context.Payments
                .AnyAsync(p =>
                    p.BookingId == booking.Id &&
                    p.Status == "Pending" &&
                    p.CreatedAtUtc >= DateTime.UtcNow.AddMinutes(-30));

            if (pendingPayment)
            {
                TempData["Error"] =
                    "A payment attempt is already pending for this booking. Please allow it to finish before trying again.";

                return RedirectToAction("MyBookings", "Booking");
            }

            var reference = $"CLUTCH-{booking.Id}-{Guid.NewGuid():N}";

            var payment = new Payment
            {
                BookingId = booking.Id,
                Provider = "Paystack",
                PaymentReference = reference,
                BookingAmountZar = booking.TotalPrice,
                AmountCharged = booking.TotalPrice,
                Currency = "ZAR",
                Status = "Pending",
                CoachPayoutStatus = "NotEligible",
                OwnerPayoutStatus = "Unpaid",
                PartnerPayoutStatus = "Unpaid",
                CreatedAtUtc = DateTime.UtcNow
            };

            SetCommission(payment);

            _context.Payments.Add(payment);

            await _context.SaveChangesAsync();

            try
            {
                var callbackUrl = Url.Action(
                    nameof(PaystackCallback),
                    "BookingPayment",
                    null,
                    Request.Scheme);

                if (string.IsNullOrWhiteSpace(callbackUrl))
                {
                    throw new InvalidOperationException(
                        "Could not create the Paystack callback URL.");
                }

                var checkoutUrl =
                    await _paystackService.InitializePaymentAsync(
                        user.Email,
                        booking.TotalPrice,
                        reference,
                        callbackUrl);

                return Redirect(checkoutUrl);
            }
            catch (Exception)
            {
                payment.Status = "Failed";

                await _context.SaveChangesAsync();

                TempData["Error"] =
                    "We could not start your Paystack payment. Please try again.";

                return RedirectToAction("MyBookings", "Booking");
            }
        }

        // ==========================================
        // PAYSTACK CALLBACK AND VERIFICATION
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> PaystackCallback(string? reference)
        {
            if (string.IsNullOrWhiteSpace(reference))
            {
                TempData["Error"] =
                    "The payment reference was not received.";

                return RedirectToAction("MyBookings", "Booking");
            }

            // Locate the existing payment using its unique
            // reference. Never trust the browser's payment status.
            var payment = await _context.Payments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p =>
                    p.PaymentReference == reference &&
                    p.Provider == "Paystack");

            if (payment == null || payment.Booking == null)
                return NotFound();

            if (payment.Status == "Completed")
            {
                TempData["Success"] =
                    "Your booking has already been paid.";

                return RedirectToAction("MyBookings", "Booking");
            }

            if (payment.Status != "Pending")
            {
                TempData["Error"] =
                    "This payment attempt is no longer active.";

                return RedirectToAction("MyBookings", "Booking");
            }

            try
            {
                var verified =
                    await _paystackService.VerifyPaymentAsync(
                        payment.PaymentReference,
                        payment.BookingAmountZar);

                if (!verified)
                {
                    payment.Status = "Failed";

                    await _context.SaveChangesAsync();

                    TempData["Error"] =
                        "Paystack could not verify this payment. If money was deducted, please contact support.";

                    return RedirectToAction("MyBookings", "Booking");
                }

                await CompletePayment(payment);
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "We could not verify your payment right now. Please contact support before attempting another payment.";

                return RedirectToAction("MyBookings", "Booking");
            }

            TempData["Success"] =
                "Payment successful! Your coaching session is confirmed.";

            return RedirectToAction("MyBookings", "Booking");
        }

        // ==========================================
        // PAYPAL CHECKOUT
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayPal(int bookingId)
        {
            var booking = await GetPayableBooking(bookingId);

            if (booking == null)
            {
                TempData["Error"] =
                    "This booking is not available for payment.";

                return RedirectToAction("MyBookings", "Booking");
            }

            var pendingPayment = await _context.Payments
                .AnyAsync(p =>
                    p.BookingId == booking.Id &&
                    p.Status == "Pending" &&
                    p.CreatedAtUtc >= DateTime.UtcNow.AddMinutes(-30));

            if (pendingPayment)
            {
                TempData["Error"] =
                    "A payment attempt is already pending for this booking.";

                return RedirectToAction("MyBookings", "Booking");
            }

            try
            {
                var returnUrl = Url.Action(
                    nameof(PayPalReturn),
                    "BookingPayment",
                    new { bookingId = booking.Id },
                    Request.Scheme);

                var cancelUrl = Url.Action(
                    nameof(PayPalCancel),
                    "BookingPayment",
                    new { bookingId = booking.Id },
                    Request.Scheme);

                if (string.IsNullOrWhiteSpace(returnUrl) ||
                    string.IsNullOrWhiteSpace(cancelUrl))
                {
                    throw new InvalidOperationException(
                        "Could not create PayPal return URLs.");
                }

                var order =
                    await _payPalService.CreateBookingOrderAsync(
                        booking.Id,
                        booking.TotalPrice,
                        returnUrl,
                        cancelUrl);

                var payment = new Payment
                {
                    BookingId = booking.Id,
                    Provider = "PayPal",
                    PaymentReference = order.OrderId,
                    BookingAmountZar = booking.TotalPrice,
                    AmountCharged = order.PriceUsd,
                    Currency = "USD",
                    ExchangeRateZarPerUsd = order.ExchangeRate,
                    ExchangeRateDate =
                        order.ExchangeRateDate.ToDateTime(
                            TimeOnly.MinValue),
                    Status = "Pending",
                    CoachPayoutStatus = "NotEligible",
                    OwnerPayoutStatus = "Unpaid",
                    PartnerPayoutStatus = "Unpaid",
                    CreatedAtUtc = DateTime.UtcNow
                };

                SetCommission(payment);

                _context.Payments.Add(payment);

                await _context.SaveChangesAsync();

                return Redirect(order.ApprovalUrl);
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "We could not start your PayPal payment. Please try again.";

                return RedirectToAction("MyBookings", "Booking");
            }
        }

        // ==========================================
        // PAYPAL RETURN AND SERVER-SIDE CAPTURE
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> PayPalReturn(
            int bookingId,
            string? token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] =
                    "PayPal did not return a valid order reference.";

                return RedirectToAction("MyBookings", "Booking");
            }

            // Match the PayPal order against the payment
            // record previously created by our server.
            var payment = await _context.Payments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p =>
                    p.BookingId == bookingId &&
                    p.PaymentReference == token &&
                    p.Provider == "PayPal");

            if (payment == null || payment.Booking == null)
                return NotFound();

            if (payment.Status == "Completed")
            {
                TempData["Success"] =
                    "Your booking has already been paid.";

                return RedirectToAction("MyBookings", "Booking");
            }

            if (payment.Status != "Pending")
            {
                TempData["Error"] =
                    "This PayPal payment attempt is no longer active.";

                return RedirectToAction("MyBookings", "Booking");
            }

            try
            {
                var captureResponse =
                    await _payPalService.CaptureOrderAsync(token);

                if (!IsValidPayPalCapture(
                    captureResponse,
                    token,
                    payment.AmountCharged))
                {
                    TempData["Error"] =
                        "PayPal has not confirmed the full payment. Please contact support if you were charged.";

                    return RedirectToAction("MyBookings", "Booking");
                }

                await CompletePayment(payment);
            }
            catch (Exception)
            {
                TempData["Error"] =
                    "We could not verify your PayPal payment. Please contact support before trying again.";

                return RedirectToAction("MyBookings", "Booking");
            }

            TempData["Success"] =
                "PayPal payment successful! Your coaching session is confirmed.";

            return RedirectToAction("MyBookings", "Booking");
        }

        // ==========================================
        // PAYPAL CANCEL
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> PayPalCancel(int bookingId)
        {
            var pendingPayments = await _context.Payments
                .Include(p => p.Booking)
                .Where(p =>
                    p.BookingId == bookingId &&
                    p.Provider == "PayPal" &&
                    p.Status == "Pending")
                .ToListAsync();

            foreach (var payment in pendingPayments)
            {
                payment.Status = "Failed";
            }

            await _context.SaveChangesAsync();

            TempData["Error"] =
                "PayPal checkout was cancelled. You have not confirmed payment.";

            return RedirectToAction("MyBookings", "Booking");
        }

        // ==========================================
        // VALIDATE PAYPAL CAPTURE RESPONSE
        // ==========================================

        private static bool IsValidPayPalCapture(
            string response,
            string expectedOrderId,
            decimal expectedAmount)
        {
            using var json = JsonDocument.Parse(response);

            var root = json.RootElement;

            if (!root.TryGetProperty("id", out var id) ||
                id.GetString() != expectedOrderId)
            {
                return false;
            }

            if (!root.TryGetProperty("status", out var status) ||
                status.GetString() != "COMPLETED")
            {
                return false;
            }

            if (!root.TryGetProperty(
                "purchase_units",
                out var purchaseUnits))
            {
                return false;
            }

            foreach (var unit in purchaseUnits.EnumerateArray())
            {
                if (!unit.TryGetProperty(
                    "payments",
                    out var payments))
                {
                    continue;
                }

                if (!payments.TryGetProperty(
                    "captures",
                    out var captures))
                {
                    continue;
                }

                foreach (var capture in captures.EnumerateArray())
                {
                    if (!capture.TryGetProperty(
                        "status",
                        out var captureStatus) ||
                        captureStatus.GetString() != "COMPLETED")
                    {
                        continue;
                    }

                    if (!capture.TryGetProperty(
                        "amount",
                        out var amount))
                    {
                        continue;
                    }

                    var currency =
                        amount.GetProperty("currency_code").GetString();

                    var value =
                        amount.GetProperty("value").GetString();

                    if (currency != "USD" ||
                        !decimal.TryParse(
                            value,
                            NumberStyles.Number,
                            CultureInfo.InvariantCulture,
                            out var capturedAmount))
                    {
                        return false;
                    }

                    return capturedAmount == expectedAmount;
                }
            }

            return false;
        }

        // ==========================================
        // COMPLETE VERIFIED PAYMENT
        // ==========================================

        private async Task CompletePayment(Payment payment)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var currentPayment = await _context.Payments
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.Id == payment.Id);

            if (currentPayment == null ||
                currentPayment.Booking == null)
            {
                throw new InvalidOperationException(
                    "Payment record could not be found.");
            }

            var booking = currentPayment.Booking;

            // Do not process the same payment twice.
            if (currentPayment.Status == "Completed")
            {
                await transaction.CommitAsync();
                return;
            }

            if (currentPayment.Status != "Pending")
            {
                throw new InvalidOperationException(
                    "This payment is no longer pending.");
            }

            // Do not allow a second payment to be allocated
            // to a booking that has already been paid.
            if (booking.PaymentStatus == "Paid")
            {
                throw new InvalidOperationException(
                    "This booking has already been paid.");
            }

            if (booking.Status != "Accepted")
            {
                throw new InvalidOperationException(
                    "This booking is no longer awaiting payment.");
            }

            currentPayment.Status = "Completed";
            currentPayment.PaidAtUtc = DateTime.UtcNow;

            currentPayment.CoachPayoutStatus = "NotEligible";
            currentPayment.OwnerPayoutStatus = "Unpaid";
            currentPayment.PartnerPayoutStatus = "Unpaid";

            booking.PaymentStatus = "Paid";
            booking.Status = "Confirmed";
            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();
        }
    }
} 