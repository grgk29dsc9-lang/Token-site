using System.ComponentModel.DataAnnotations;

namespace Clutchova.Models
{
    public class Game
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [StringLength(20)]
        public string Icon { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
} 