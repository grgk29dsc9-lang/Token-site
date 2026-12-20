using System.ComponentModel.DataAnnotations;

namespace Clutchova.Models
{
    public class CoachingCategory
    {
        public int Id { get; set; }

        public int GameId { get; set; }

        public Game? Game { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
} 