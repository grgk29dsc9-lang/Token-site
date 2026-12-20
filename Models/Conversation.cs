using System.ComponentModel.DataAnnotations;

namespace Clutchova.Models
{
    public class Conversation
    {
        public int Id { get; set; }

        [Required]
        public string PlayerId { get; set; } = string.Empty;

        [Required]
        public string CoachId { get; set; } = string.Empty;

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? LastMessageAtUtc { get; set; }

        public ICollection<ChatMessage> Messages { get; set; }
            = new List<ChatMessage>();
    }
} 