using Clutchova.Data;
using Clutchova.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ==========================================
        // DISPLAY APPLICATIONS
        // ==========================================

        public async Task<IActionResult> Index()
        {
            var applications = await _context.CoachApplications
                .Include(a => a.User)
                .Include(a => a.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .OrderBy(a => a.Status == "Pending" ? 0 : 1)
                .ThenByDescending(a => a.CreatedAt)
                .ToListAsync();

            return View(applications);
        }

        // ==========================================
        // APPROVE ONE SPECIALISATION
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(
            int id,
            decimal hourlyRate)
        {
            if (hourlyRate < 1 || hourlyRate > 10000)
            {
                TempData["Error"] =
                    "Hourly rate must be between R1 and R10,000.";

                return RedirectToAction(nameof(Index));
            }

            var application = await _context.CoachApplications
                .Include(a => a.CoachingSpecialization)
                    .ThenInclude(s => s!.CoachingCategory)
                        .ThenInclude(c => c!.Game)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
                return NotFound();

            if (application.Status != "Pending")
            {
                TempData["Error"] =
                    "This application has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            var applicant = await _userManager.FindByIdAsync(
                application.UserId);

            if (applicant == null)
            {
                TempData["Error"] =
                    "The user associated with this application could not be found.";

                return RedirectToAction(nameof(Index));
            }

            if (application.CoachingSpecialization?.CoachingCategory?.Game == null)
            {
                TempData["Error"] =
                    "The application's game or specialisation could not be found.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // CREATE OR UPDATE COACH PROFILE

                var profile = await _context.CoachProfiles
                    .FirstOrDefaultAsync(p =>
                        p.UserId == application.UserId);

                if (profile == null)
                {
                    profile = new CoachProfile
                    {
                        UserId = application.UserId,

                        DisplayName = application.GamingUsername,

                        Game = application.CoachingSpecialization
                            .CoachingCategory.Game.Name,

                        Bio = application.Bio.Length > 1000
                            ? application.Bio[..1000]
                            : application.Bio,

                        Experience = application.Experience.Length > 100
                            ? application.Experience[..100]
                            : application.Experience,

                        HourlyRate = hourlyRate,

                        IsApproved = true,
                        IsAvailable = false,
                        IsSuspended = false,
                        IsListed = true,

                        ApplicationStatus = "Approved"
                    };

                    _context.CoachProfiles.Add(profile);

                    await _context.SaveChangesAsync();
                }
                else
                {
                    profile.IsApproved = true;
                    profile.ApplicationStatus = "Approved";
                }

                // ADD APPROVED SPECIALISATION

                var existingSpecialization =
                    await _context.CoachProfileSpecializations
                        .FirstOrDefaultAsync(s =>
                            s.CoachProfileId == profile.Id &&
                            s.CoachingSpecializationId ==
                            application.CoachingSpecializationId);

                if (existingSpecialization == null)
                {
                    var approvedSpecialization =
                        new CoachProfileSpecialization
                        {
                            CoachProfileId = profile.Id,

                            CoachingSpecializationId =
                                application.CoachingSpecializationId,

                            HourlyRate = hourlyRate,

                            IsAvailable = false,

                            ApprovedAt = DateTime.UtcNow
                        };

                    _context.CoachProfileSpecializations.Add(
                        approvedSpecialization);
                }
                else
                {
                    existingSpecialization.HourlyRate = hourlyRate;
                    existingSpecialization.ApprovedAt = DateTime.UtcNow;
                }

                // UPDATE APPLICATION STATUS

                application.Status = "Approved";

                application.ReviewedByUserId =
                    _userManager.GetUserId(User);

                application.ReviewedAt = DateTime.UtcNow;

                // ENSURE COACH ROLE EXISTS

                if (!await _roleManager.RoleExistsAsync("Coach"))
                {
                    var createRoleResult =
                        await _roleManager.CreateAsync(
                            new IdentityRole("Coach"));

                    if (!createRoleResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        TempData["Error"] =
                            "Could not create Coach role: " +
                            string.Join(", ",
                                createRoleResult.Errors.Select(e => e.Description));

                        return RedirectToAction(nameof(Index));
                    }
                }

                // REMOVE PLAYER ROLE

                if (await _userManager.IsInRoleAsync(
                    applicant, "Player"))
                {
                    var removePlayerResult =
                        await _userManager.RemoveFromRoleAsync(
                            applicant, "Player");

                    if (!removePlayerResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        TempData["Error"] =
                            "Could not remove Player role: " +
                            string.Join(", ",
                                removePlayerResult.Errors.Select(e => e.Description));

                        return RedirectToAction(nameof(Index));
                    }
                }

                // ASSIGN COACH ROLE

                if (!await _userManager.IsInRoleAsync(
                    applicant, "Coach"))
                {
                    var addCoachResult =
                        await _userManager.AddToRoleAsync(
                            applicant, "Coach");

                    if (!addCoachResult.Succeeded)
                    {
                        await transaction.RollbackAsync();

                        TempData["Error"] =
                            "Could not assign Coach role: " +
                            string.Join(", ",
                                addCoachResult.Errors.Select(e => e.Description));

                        return RedirectToAction(nameof(Index));
                    }
                }

                // SAVE EVERYTHING

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["Success"] =
                    $"{application.CoachingSpecialization.Name} approved successfully! " +
                    $"{applicant.Email} now has Coach access.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["Error"] =
                    "Something went wrong while approving this coach. No changes were committed.";

                return RedirectToAction(nameof(Index));
            }
        }

        // ==========================================
        // REJECT ONE SPECIALISATION
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(
            int id,
            string? adminNotes)
        {
            var application = await _context.CoachApplications
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
                return NotFound();

            if (application.Status != "Pending")
            {
                TempData["Error"] =
                    "This application has already been reviewed.";

                return RedirectToAction(nameof(Index));
            }

            application.Status = "Rejected";
            application.AdminNotes = adminNotes;

            application.ReviewedByUserId =
                _userManager.GetUserId(User);

            application.ReviewedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Specialisation rejected successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // COACH MANAGEMENT
        // ==========================================

        // DISPLAY ALL COACH PROFILES

        public async Task<IActionResult> ManageCoaches()
        {
            var coaches = await _context.CoachProfiles
                .Include(c => c.User)
                .Include(c => c.Specializations)
                    .ThenInclude(s => s.CoachingSpecialization)
                        .ThenInclude(s => s!.CoachingCategory)
                            .ThenInclude(c => c!.Game)
                .OrderBy(c => c.DisplayName)
                .ToListAsync();

            return View(coaches);
        }

        // ==========================================
        // SUSPEND COACH
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SuspendCoach(int id)
        {
            var coach = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.Id == id);

            if (coach == null)
                return NotFound();

            coach.IsSuspended = true;
            coach.IsAvailable = false;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{coach.DisplayName} has been suspended.";

            return RedirectToAction(nameof(ManageCoaches));
        }

        // ==========================================
        // REINSTATE COACH
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReinstateCoach(int id)
        {
            var coach = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.Id == id);

            if (coach == null)
                return NotFound();

            coach.IsSuspended = false;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{coach.DisplayName} has been reinstated.";

            return RedirectToAction(nameof(ManageCoaches));
        }

        // ==========================================
        // REMOVE FROM MARKETPLACE
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveFromMarketplace(int id)
        {
            var coach = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.Id == id);

            if (coach == null)
                return NotFound();

            coach.IsListed = false;
            coach.IsAvailable = false;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{coach.DisplayName} has been removed from the marketplace.";

            return RedirectToAction(nameof(ManageCoaches));
        }

        // ==========================================
        // RESTORE MARKETPLACE LISTING
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreMarketplaceListing(int id)
        {
            var coach = await _context.CoachProfiles
                .FirstOrDefaultAsync(c => c.Id == id);

            if (coach == null)
                return NotFound();

            coach.IsListed = true;

            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"{coach.DisplayName}'s marketplace listing has been restored.";

            return RedirectToAction(nameof(ManageCoaches));
        }
    }
} 