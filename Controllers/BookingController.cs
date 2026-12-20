using Clutchova.Data;
using Clutchova.Models;
using Clutchova.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    [Authorize]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public BookingController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // CREATE BOOKING - GET
        // ==========================================

        [Authorize(Roles = "Player")]
        [HttpGet]
        public async Task<IActionResult> Create(
            int coachProfileId,
            int specializationId)
        {
            var coach = await _context.CoachProfiles
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .FirstOrDefaultAsync(c =>
                    c.Id == coachProfileId &&
                    c.IsApproved &&
                    c.IsListed &&
                    !c.IsSuspended);

            if (coach == null)
                return NotFound();

            var specialization = coach.Specializations
                .FirstOrDefault(s =>
                    s.CoachingSpecializationId == specializationId);

            if (specialization == null ||
                !coach.IsAvailable ||
                !specialization.IsAvailable)
            {
                TempData["Error"] =
                    "This coaching service is currently unavailable.";

                return RedirectToAction(
                    "Details",
                    "Coach",
                    new { id = coachProfileId });
            }

            var model = new CreateBookingViewModel
            {
                CoachProfileId = coachProfileId,
                SpecializationId = specializationId,
                SessionDate = DateTime.Today.AddDays(1),
                SessionTime = new TimeSpan(18, 0, 0),
                DurationMinutes = 60
            };

            ViewBag.CoachName = coach.DisplayName;

            ViewBag.GameName =
                specialization.CoachingSpecialization!
                    .CoachingCategory!.Game!.Name;

            ViewBag.SpecializationName =
                specialization.CoachingSpecialization!.Name;

            ViewBag.HourlyRate = specialization.HourlyRate;

            return View(model);
        }

        // ==========================================
        // CREATE BOOKING - POST
        // ==========================================

        [Authorize(Roles = "Player")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            CreateBookingViewModel model)
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Challenge();

            var coach = await _context.CoachProfiles
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .FirstOrDefaultAsync(c =>
                    c.Id == model.CoachProfileId &&
                    c.IsApproved &&
                    c.IsListed &&
                    !c.IsSuspended);

            if (coach == null)
                return NotFound();

            var specialization = coach.Specializations
                .FirstOrDefault(s =>
                    s.CoachingSpecializationId == model.SpecializationId);

            if (specialization == null ||
                !coach.IsAvailable ||
                !specialization.IsAvailable)
            {
                ModelState.AddModelError(
                    "",
                    "This coach or specialisation is no longer available.");
            }

            if (coach.UserId == userId)
            {
                ModelState.AddModelError(
                    "",
                    "You cannot book your own coaching profile.");
            }

            var southAfricanTime = GetSouthAfricanTimeZone();

            var currentSouthAfricanDate =
                TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.UtcNow,
                    southAfricanTime).Date;

            if (model.SessionDate.Date <= currentSouthAfricanDate)
            {
                ModelState.AddModelError(
                    nameof(model.SessionDate),
                    "Please select a future date.");
            }

            if (model.SessionTime < TimeSpan.Zero ||
                model.SessionTime >= TimeSpan.FromDays(1))
            {
                ModelState.AddModelError(
                    nameof(model.SessionTime),
                    "Please select a valid session time.");
            }

            if (model.SessionTime.Minutes % 30 != 0 ||
                model.SessionTime.Seconds != 0 ||
                model.SessionTime.Milliseconds != 0)
            {
                ModelState.AddModelError(
                    nameof(model.SessionTime),
                    "Please select a time on a 30-minute interval.");
            }

            if (model.DurationMinutes < 30 ||
                model.DurationMinutes > 180 ||
                model.DurationMinutes % 30 != 0)
            {
                ModelState.AddModelError(
                    nameof(model.DurationMinutes),
                    "Choose a duration between 30 and 180 minutes in 30-minute intervals.");
            }

            DateTime sessionLocal = DateTime.SpecifyKind(
                model.SessionDate.Date.Add(model.SessionTime),
                DateTimeKind.Unspecified);

            DateTime sessionStartUtc = DateTime.MinValue;

            if (southAfricanTime.IsInvalidTime(sessionLocal) ||
                southAfricanTime.IsAmbiguousTime(sessionLocal))
            {
                ModelState.AddModelError(
                    "",
                    "The selected session time is invalid.");
            }
            else
            {
                try
                {
                    sessionStartUtc = TimeZoneInfo.ConvertTimeToUtc(
                        sessionLocal,
                        southAfricanTime);
                }
                catch (ArgumentException)
                {
                    ModelState.AddModelError(
                        "",
                        "The selected session time is invalid.");
                }
            }

            if (sessionStartUtc != DateTime.MinValue &&
                sessionStartUtc <= DateTime.UtcNow.AddHours(1))
            {
                ModelState.AddModelError(
                    "",
                    "Please book at least one hour in advance.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.CoachName = coach.DisplayName;

                ViewBag.GameName =
                    specialization?.CoachingSpecialization?
                        .CoachingCategory?.Game?.Name;

                ViewBag.SpecializationName =
                    specialization?.CoachingSpecialization?.Name;

                ViewBag.HourlyRate =
                    specialization?.HourlyRate ?? 0m;

                return View(model);
            }

            DateTime sessionEndUtc =
                sessionStartUtc.AddMinutes(model.DurationMinutes);

            // ==========================================
            // CHECK FOR OVERLAPPING BOOKINGS
            // ==========================================

            var conflictingBooking = await _context.Bookings
                .Where(b =>
                    b.CoachProfileId == coach.Id &&
                    (b.Status == "Accepted" ||
                     b.Status == "Confirmed" ||
                     b.Status == "Completed"))
                .AnyAsync(b =>
                    sessionStartUtc <
                        b.SessionStartUtc.AddMinutes(b.DurationMinutes) &&
                    sessionEndUtc > b.SessionStartUtc);

            if (conflictingBooking)
            {
                ModelState.AddModelError(
                    "",
                    "This coach already has a booking during that time.");

                ViewBag.CoachName = coach.DisplayName;

                ViewBag.GameName =
                    specialization!.CoachingSpecialization!
                        .CoachingCategory!.Game!.Name;

                ViewBag.SpecializationName =
                    specialization.CoachingSpecialization!.Name;

                ViewBag.HourlyRate = specialization.HourlyRate;

                return View(model);
            }

            // ==========================================
            // CALCULATE PRICE ON THE SERVER
            // ==========================================

            decimal hourlyRate = specialization!.HourlyRate;

            if (hourlyRate <= 0)
            {
                TempData["Error"] =
                    "This coaching service has an invalid hourly rate.";

                return RedirectToAction(
                    "Details",
                    "Coach",
                    new { id = coach.Id });
            }

            decimal totalPrice = Math.Round(
                hourlyRate * model.DurationMinutes / 60m,
                2,
                MidpointRounding.AwayFromZero);

            var booking = new Booking
            {
                PlayerId = userId,

                CoachProfileId = coach.Id,

                CoachingSpecializationId =
                    specialization.CoachingSpecializationId,

                SessionStartUtc = sessionStartUtc,

                DurationMinutes = model.DurationMinutes,

                HourlyRate = hourlyRate,

                TotalPrice = totalPrice,

                PlayerMessage = model.PlayerMessage?.Trim(),

                Status = "Pending",

                PaymentStatus = "Unpaid",

                CreatedAtUtc = DateTime.UtcNow
            };

            _context.Bookings.Add(booking);

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your coaching request has been sent successfully!";

            return RedirectToAction(nameof(MyBookings));
        }

        // ==========================================
        // PLAYER BOOKINGS
        // ==========================================

        [Authorize(Roles = "Player")]
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var userId = _userManager.GetUserId(User);

            var bookings = await _context.Bookings
                .Include(b => b.CoachProfile)
                .Include(b => b.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .Where(b => b.PlayerId == userId)
                .OrderByDescending(b => b.CreatedAtUtc)
                .ToListAsync();

            return View(bookings);
        }

        // ==========================================
        // COACH BOOKINGS
        // ==========================================

        [Authorize(Roles = "Coach")]
        [HttpGet]
        public async Task<IActionResult> CoachBookings()
        {
            var userId = _userManager.GetUserId(User);

            var profile = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (profile == null)
                return NotFound();

            var bookings = await _context.Bookings
                .Include(b => b.Player)
                .Include(b => b.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .Where(b => b.CoachProfileId == profile.Id)
                .OrderByDescending(b => b.CreatedAtUtc)
                .ToListAsync();

            return View(bookings);
        }

        // ==========================================
        // ACCEPT BOOKING
        // ==========================================

        [Authorize(Roles = "Coach")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var userId = _userManager.GetUserId(User);

            var profile = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (profile == null)
                return NotFound();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.CoachProfileId == profile.Id);

            if (booking == null)
                return NotFound();

            if (booking.Status != "Pending")
            {
                TempData["Error"] =
                    "This booking is no longer pending.";

                return RedirectToAction(nameof(CoachBookings));
            }

            if (!profile.IsApproved ||
                profile.IsSuspended ||
                !profile.IsListed)
            {
                TempData["Error"] =
                    "Your coach profile cannot accept bookings.";

                return RedirectToAction(nameof(CoachBookings));
            }

            var specializationAvailable =
                await _context.CoachProfileSpecializations
                    .AnyAsync(s =>
                        s.CoachProfileId == profile.Id &&
                        s.CoachingSpecializationId ==
                            booking.CoachingSpecializationId &&
                        s.IsAvailable);

            if (!specializationAvailable || !profile.IsAvailable)
            {
                TempData["Error"] =
                    "This coaching service is currently unavailable.";

                return RedirectToAction(nameof(CoachBookings));
            }

            DateTime sessionEndUtc =
                booking.SessionStartUtc.AddMinutes(
                    booking.DurationMinutes);

            var conflict = await _context.Bookings
                .Where(b =>
                    b.Id != booking.Id &&
                    b.CoachProfileId == profile.Id &&
                    (b.Status == "Accepted" ||
                     b.Status == "Confirmed" ||
                     b.Status == "Completed"))
                .AnyAsync(b =>
                    booking.SessionStartUtc <
                        b.SessionStartUtc.AddMinutes(b.DurationMinutes) &&
                    sessionEndUtc > b.SessionStartUtc);

            if (conflict)
            {
                TempData["Error"] =
                    "You already have another booking during this time.";

                return RedirectToAction(nameof(CoachBookings));
            }

            booking.Status = "Accepted";

            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Booking accepted! The player can now proceed to payment.";

            return RedirectToAction(nameof(CoachBookings));
        }

        // ==========================================
        // DECLINE BOOKING
        // ==========================================

        [Authorize(Roles = "Coach")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id)
        {
            var userId = _userManager.GetUserId(User);

            var profile = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (profile == null)
                return NotFound();

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.CoachProfileId == profile.Id);

            if (booking == null)
                return NotFound();

            if (booking.Status != "Pending")
            {
                TempData["Error"] =
                    "Only pending bookings can be declined.";

                return RedirectToAction(nameof(CoachBookings));
            }

            booking.Status = "Declined";

            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Booking declined.";

            return RedirectToAction(nameof(CoachBookings));
        }

        // ==========================================
        // CANCEL BOOKING
        // ==========================================

        [Authorize(Roles = "Player")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var userId = _userManager.GetUserId(User);

            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.PlayerId == userId);

            if (booking == null)
                return NotFound();

            if (booking.Status != "Pending" &&
                booking.Status != "Accepted")
            {
                TempData["Error"] =
                    "This booking cannot be cancelled.";

                return RedirectToAction(nameof(MyBookings));
            }

            // Never allow a player to cancel an already-paid booking.
            if (booking.PaymentStatus == "Paid")
            {
                TempData["Error"] =
                    "This booking has already been paid. Please contact support for assistance.";

                return RedirectToAction(nameof(MyBookings));
            }

            // Prevent cancellation while an external payment
            // checkout is still being processed.
            var pendingPayment = await _context.Payments
                .AnyAsync(p =>
                    p.BookingId == booking.Id &&
                    p.Status == "Pending");

            if (pendingPayment)
            {
                TempData["Error"] =
                    "A payment attempt is still pending for this booking. Please allow the payment process to finish before cancelling.";

                return RedirectToAction(nameof(MyBookings));
            }

            booking.Status = "Cancelled";

            booking.UpdatedAtUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your booking has been cancelled.";

            return RedirectToAction(nameof(MyBookings));
        }

        // ==========================================
        // SOUTH AFRICAN TIME ZONE
        // ==========================================

        private static TimeZoneInfo GetSouthAfricanTimeZone()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "South Africa Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.FindSystemTimeZoneById(
                    "Africa/Johannesburg");
            }
        }
    }
} 