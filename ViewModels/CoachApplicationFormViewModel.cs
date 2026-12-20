using System.ComponentModel.DataAnnotations;

namespace Clutchova.ViewModels
{
    public class CoachApplicationFormViewModel
    {
        [Required]
        [StringLength(50)]
        public string GamingUsername { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int GameId { get; set; }

        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }

        public List<int> CoachingSpecializationIds { get; set; }
            = new();

        [Required]
        [StringLength(2000)]
        public string Experience { get; set; } = string.Empty;

        [StringLength(1000)]
        public string CompetitiveAchievements { get; set; }
            = string.Empty;

        // Primary proof must remain a valid URL.
        [Required]
        [Url]
        [StringLength(500)]
        public string ProofUrl { get; set; } = string.Empty;

        // Accept usernames OR complete URLs.
        [StringLength(500)]
        public string? TrackerUrl { get; set; }

        [StringLength(500)]
        public string? YouTubeUrl { get; set; }

        [StringLength(500)]
        public string? TwitchUrl { get; set; }

        [StringLength(2000)]
        public string Bio { get; set; } = string.Empty;

        [Range(1, 10000)]
        public decimal HourlyRate { get; set; }
    }
} 