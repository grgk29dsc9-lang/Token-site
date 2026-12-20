using System.ComponentModel.DataAnnotations;

namespace Clutchova.Models
{
    public class ChatMessage
    {
        public int Id { get; set; }

        public int ConversationId { get; set; }

        public Conversation? Conversation { get; set; }

        [Required]
        public string SenderId { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Message { get; set; } = string.Empty;

        public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;
    }
} 