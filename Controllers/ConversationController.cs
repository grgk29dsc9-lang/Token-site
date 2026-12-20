using Clutchova.Data;
using Clutchova.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Controllers
{
    [Authorize]
    public class ConversationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ConversationController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==========================================
        // OPEN A CONVERSATION FROM A BOOKING
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Open(int bookingId)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var booking = await _context.Bookings
                .Include(b => b.CoachProfile)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.CoachProfile == null)
                return NotFound();

            var playerId = booking.PlayerId;
            var coachId = booking.CoachProfile.UserId;

            // Only the player or the coach on this booking can open the chat.

            if (userId != playerId && userId != coachId)
                return Forbid();

            // Do not allow new conversations for declined or cancelled bookings.

            if (booking.Status == "Declined" ||
                booking.Status == "Cancelled")
            {
                TempData["Error"] =
                    "Messaging is unavailable for this booking.";

                return RedirectToAction(
                    "MyBookings", "Booking");
            }

            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c =>
                    c.PlayerId == playerId &&
                    c.CoachId == coachId);

            if (conversation == null)
            {
                conversation = new Conversation
                {
                    PlayerId = playerId,
                    CoachId = coachId,
                    CreatedAtUtc = DateTime.UtcNow
                };

                _context.Conversations.Add(conversation);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                nameof(Index),
                new { id = conversation.Id });
        }

        // ==========================================
        // MESSENGER
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> Index(int? id)
        {
            var userId = _userManager.GetUserId(User);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            Conversation? selectedConversation = null;

            if (id.HasValue)
            {
                selectedConversation = await _context.Conversations
                    .Include(c => c.Messages)
                    .FirstOrDefaultAsync(c =>
                        c.Id == id.Value &&
                        (c.PlayerId == userId ||
                         c.CoachId == userId));

                if (selectedConversation == null)
                    return NotFound();

                // Mark messages from the other participant as read.

                var unreadMessages = selectedConversation.Messages
                    .Where(m =>
                        m.SenderId != userId &&
                        !m.IsRead);

                foreach (var message in unreadMessages)
                {
                    message.IsRead = true;
                }

                await _context.SaveChangesAsync();
            }

            var conversations = await _context.Conversations
                .Include(c => c.Messages)
                .Where(c =>
                    c.PlayerId == userId ||
                    c.CoachId == userId)
                .OrderByDescending(c => c.LastMessageAtUtc)
                .ThenByDescending(c => c.CreatedAtUtc)
                .ToListAsync();

            // Load the other participant's email for each conversation.

            var otherUsers = new Dictionary<int, string>();

            var unreadCounts = new Dictionary<int, int>();

            foreach (var conversation in conversations)
            {
                var otherUserId =
                    conversation.PlayerId == userId
                        ? conversation.CoachId
                        : conversation.PlayerId;

                var otherUser =
                    await _userManager.FindByIdAsync(otherUserId);

                otherUsers[conversation.Id] =
                    otherUser?.Email ?? "Clutchova User";

                unreadCounts[conversation.Id] =
                    conversation.Messages.Count(m =>
                        m.SenderId != userId &&
                        !m.IsRead);
            }

            ViewBag.CurrentUserId = userId;
            ViewBag.OtherUsers = otherUsers;
            ViewBag.UnreadCounts = unreadCounts;
            ViewBag.SelectedConversation = selectedConversation;

            return View(conversations);
        }
    }
} 