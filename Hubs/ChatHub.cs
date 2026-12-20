using Clutchova.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Clutchova.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        private readonly ApplicationDbContext _context;

        public ChatHub(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task JoinConversation(int conversationId)
        {
            var userId = Context.UserIdentifier;

            if (string.IsNullOrEmpty(userId))
                throw new HubException("You must be logged in.");

            var isParticipant = await _context.Conversations
                .AnyAsync(c =>
                    c.Id == conversationId &&
                    (c.PlayerId == userId || c.CoachId == userId));

            if (!isParticipant)
                throw new HubException("You cannot access this conversation.");

            await Groups.AddToGroupAsync(
                Context.ConnectionId,
                GetConversationGroup(conversationId));
        }

        public async Task SendMessage(int conversationId, string message)
        {
            var senderId = Context.UserIdentifier;

            if (string.IsNullOrEmpty(senderId))
                throw new HubException("You must be logged in.");

            if (string.IsNullOrWhiteSpace(message))
                throw new HubException("Message cannot be empty.");

            message = message.Trim();

            if (message.Length > 2000)
                throw new HubException("Messages cannot exceed 2000 characters.");

            var conversation = await _context.Conversations
                .FirstOrDefaultAsync(c =>
                    c.Id == conversationId &&
                    (c.PlayerId == senderId || c.CoachId == senderId));

            if (conversation == null)
                throw new HubException("Conversation not found.");

            var chatMessage = new Models.ChatMessage
            {
                ConversationId = conversationId,
                SenderId = senderId,
                Message = message,
                SentAtUtc = DateTime.UtcNow,
                IsRead = false
            };

            _context.ChatMessages.Add(chatMessage);

            conversation.LastMessageAtUtc = chatMessage.SentAtUtc;

            await _context.SaveChangesAsync();

            await Clients.Group(GetConversationGroup(conversationId))
                .SendAsync(
                    "ReceiveMessage",
                    chatMessage.Id,
                    conversationId,
                    senderId,
                    message,
                    chatMessage.SentAtUtc.ToString("o"));
        }

        private static string GetConversationGroup(int conversationId)
        {
            return $"conversation-{conversationId}";
        }
    }
} 