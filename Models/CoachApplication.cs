using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Clutchova.Models
{
    public class CoachApplication
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public IdentityUser? User { get; set; }

        public int CoachingSpecializationId { get; set; }

        public CoachingSpecialization? CoachingSpecialization { get; set; }

        [Required]
        [StringLength(50)]
        public string GamingUsername { get; set; } = string.Empty;

        [Required]
        [StringLength(2000)]
        public string Experience { get; set; } = string.Empty;

        [Required]
        [Url]
        [StringLength(500)]
        public string ProofUrl { get; set; } = string.Empty;

        [Url]
        [StringLength(500)]
        public string? TrackerUrl { get; set; }

        [Url]
        [StringLength(500)]
        public string? YouTubeUrl { get; set; }

        [Url]
        [StringLength(500)]
        public string? TwitchUrl { get; set; }

        [StringLength(1000)]
        public string CompetitiveAchievements { get; set; } = string.Empty;

        [StringLength(2000)]
        public string Bio { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 10000)]
        public decimal HourlyRate { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Pending";

        [StringLength(1000)]
        public string? AdminNotes { get; set; }

        public string? ReviewedByUserId { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public bool IsAvailable { get; set; } = false;
    }
} 