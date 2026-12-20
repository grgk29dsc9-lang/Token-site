using Clutchova.Data;
using Clutchova.Models;
using Clutchova.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    public class CoachController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CoachController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // COACH MARKETPLACE
        // ==========================================

        public async Task<IActionResult> Index(string? game)

        {
            var coaches = _context.CoachProfiles
                .Where(c =>
                    c.IsApproved &&
                    c.IsListed &&
                    !c.IsSuspended &&
                    c.Specializations.Any())
                .Include(c => c.User)
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(game))
            {
                coaches = coaches.Where(c =>
                    c.Specializations.Any(s =>
                        s.CoachingSpecialization != null &&
                        s.CoachingSpecialization.CoachingCategory != null &&
                        s.CoachingSpecialization.CoachingCategory.Game != null &&
                        s.CoachingSpecialization.CoachingCategory.Game.Name == game));
            }

            ViewBag.Games = await _context.Games
                .OrderBy(g => g.Name)
                .ToListAsync();

            ViewBag.SelectedGame = game;

            var result = await coaches
                .OrderByDescending(c => c.IsAvailable)
                .ToListAsync();

            return View(result);
        }
        // ==========================================
        // PUBLIC COACH PROFILE
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var coach = await _context.CoachProfiles
                .AsNoTracking()
                .Include(c => c.User)
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .FirstOrDefaultAsync(c =>
                    c.Id == id &&
                    c.IsApproved &&
                    c.IsListed &&
                    !c.IsSuspended);

            if (coach == null)
            {
                return NotFound();
            }

            var applications = await _context.CoachApplications
                .AsNoTracking()
                .Include(a => a.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .Where(a =>
                    a.UserId == coach.UserId &&
                    a.Status == "Approved")
                .OrderBy(a => a.CoachingSpecialization!.Name)
                .ToListAsync();

            ViewBag.Applications = applications;

            return View(coach);
        } 
        // ==========================================
        // COACH DASHBOARD
        // ==========================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User);

            if (userId == null)
                return Challenge();

            var profile = await _context.CoachProfiles
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            var applications = await _context.CoachApplications
                .Include(a => a.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .Where(a => a.UserId == userId)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            var model = new CoachDashboardViewModel
            {
                Profile = profile,
                Applications = applications
            };

            return View(model);
        }

        // ==========================================
        // TOGGLE COACH AVAILABILITY
        // ==========================================

        [Authorize(Roles = "Coach")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAvailability()
        {
            var userId = _userManager.GetUserId(User);

            var profile = await _context.CoachProfiles
                .Include(c => c.Specializations)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (profile == null)
                return NotFound();

            if (!profile.IsApproved || profile.IsSuspended)
            {
                TempData["Error"] =
                    "Your coach profile cannot change availability at this time.";

                return RedirectToAction(nameof(Dashboard));
            }

            profile.IsAvailable = !profile.IsAvailable;

            foreach (var specialization in profile.Specializations)
            {
                specialization.IsAvailable = profile.IsAvailable;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = profile.IsAvailable
                ? "You are now marked as available!"
                : "You are now marked as unavailable.";

            return RedirectToAction(nameof(Dashboard));
        }

        // ==========================================
        // UPDATE SPECIALISATION HOURLY RATE
        // ==========================================

        [Authorize(Roles = "Coach")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRate(
            int id,
            decimal hourlyRate)
        {
            if (hourlyRate < 1 || hourlyRate > 10000)
            {
                TempData["Error"] =
                    "Hourly rate must be between R1 and R10,000.";

                return RedirectToAction(nameof(Dashboard));
            }

            var userId = _userManager.GetUserId(User);

            var profile = await _context.CoachProfiles
                .Include(c => c.Specializations)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (profile == null)
                return NotFound();

            if (!profile.IsApproved || profile.IsSuspended)
            {
                TempData["Error"] =
                    "Your profile cannot be updated at this time.";

                return RedirectToAction(nameof(Dashboard));
            }

            var specialization = profile.Specializations
                .FirstOrDefault(s => s.CoachingSpecializationId == id);

            if (specialization == null)
                return NotFound();

            specialization.HourlyRate = hourlyRate;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your coaching rate has been updated successfully!";

            return RedirectToAction(nameof(Dashboard));
        }

        // ==========================================
        // COACH APPLICATION - GET
        // ==========================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Apply()
        {
            var model = new CoachApplicationFormViewModel();

            await LoadFormOptions(model);

            return View(model);
        }

        // ==========================================
        // COACH APPLICATION - POST
        // ==========================================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(
            CoachApplicationFormViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();

            var selectedIds = model.CoachingSpecializationIds
                .Distinct()
                .ToList();

            if (!selectedIds.Any())
            {
                ModelState.AddModelError(
                    "CoachingSpecializationIds",
                    "Select at least one specialization.");
            }

            var specializations = await _context.CoachingSpecializations
                .Include(s => s.CoachingCategory)
                .Where(s =>
                    selectedIds.Contains(s.Id) &&
                    s.IsActive &&
                    s.CoachingCategoryId == model.CategoryId &&
                    s.CoachingCategory!.GameId == model.GameId)
                .ToListAsync();

            if (specializations.Count != selectedIds.Count)
            {
                ModelState.AddModelError(
                    "CoachingSpecializationIds",
                    "One or more selected specializations are invalid.");
            }

            if (!ModelState.IsValid)
            {
                await LoadFormOptions(model);
                return View(model);
            }

            var existingApplications = await _context.CoachApplications
                .Where(a =>
                    a.UserId == user.Id &&
                    selectedIds.Contains(a.CoachingSpecializationId))
                .ToListAsync();

            if (existingApplications.Any(a =>
                a.Status != "Rejected"))
            {
                ModelState.AddModelError(
                    "",
                    "You already have a pending or approved application for one of these specializations.");

                await LoadFormOptions(model);
                return View(model);
            }

            foreach (var specialization in specializations)
            {
                var application = existingApplications
                    .FirstOrDefault(a =>
                        a.CoachingSpecializationId == specialization.Id);

                if (application == null)
                {
                    application = new CoachApplication
                    {
                        UserId = user.Id,
                        CoachingSpecializationId = specialization.Id
                    };

                    _context.CoachApplications.Add(application);
                }

                application.GamingUsername = model.GamingUsername.Trim();
                application.Experience = model.Experience.Trim();

                application.CompetitiveAchievements =
                    model.CompetitiveAchievements.Trim();

                application.ProofUrl = model.ProofUrl.Trim();
                application.TrackerUrl = model.TrackerUrl;
                application.YouTubeUrl = model.YouTubeUrl;
                application.TwitchUrl = model.TwitchUrl;

                application.Bio = model.Bio;
                application.HourlyRate = model.HourlyRate;

                application.Status = "Pending";
                application.IsAvailable = false;
                application.AdminNotes = null;
                application.ReviewedByUserId = null;
                application.ReviewedAt = null;
                application.CreatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(ApplicationSubmitted));
        }

        // ==========================================
        // APPLICATION SUBMITTED
        // ==========================================

        public IActionResult ApplicationSubmitted()
        {
            return View();
        }

        // ==========================================
        // LOAD CATEGORIES
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetCategories(int gameId)
        {
            var categories = await _context.CoachingCategories
                .Where(c => c.GameId == gameId && c.IsActive)
                .OrderBy(c => c.Name)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name
                })
                .ToListAsync();

            return Json(categories);
        }

        // ==========================================
        // LOAD SPECIALISATIONS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> GetSpecializations(int categoryId)
        {
            var specializations =
                await _context.CoachingSpecializations
                .Where(s =>
                    s.CoachingCategoryId == categoryId &&
                    s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new
                {
                    id = s.Id,
                    name = s.Name
                })
                .ToListAsync();

            return Json(specializations);
        }

        // ==========================================
        // LOAD APPLICATION FORM OPTIONS
        // ==========================================

        private async Task LoadFormOptions(
            CoachApplicationFormViewModel model)
        {
            ViewBag.Games = await _context.Games
                .OrderBy(g => g.Name)
                .ToListAsync();

            ViewBag.Categories = await _context.CoachingCategories
                .Where(c => c.GameId == model.GameId && c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Specializations =
                await _context.CoachingSpecializations
                .Where(s =>
                    s.CoachingCategoryId == model.CategoryId &&
                    s.IsActive)
                .OrderBy(s => s.Name)
                .ToListAsync();
        }
    }
} 