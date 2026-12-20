using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Clutchova.Models
{
    public class Booking
    {
        public int Id { get; set; }

        // PLAYER
        [Required]
        public string PlayerId { get; set; } = string.Empty;

        public IdentityUser? Player { get; set; }

        // COACH
        public int CoachProfileId { get; set; }

        public CoachProfile? CoachProfile { get; set; }

        // SPECIALISATION
        public int CoachingSpecializationId { get; set; }

        public CoachingSpecialization? CoachingSpecialization { get; set; }

        // SESSION DETAILS
        [Required]
        public DateTime SessionStartUtc { get; set; }

        [Range(30, 180)]
        public int DurationMinutes { get; set; } = 60;

        [Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        [StringLength(1000)]
        public string? PlayerMessage { get; set; }

        // BOOKING STATUS
        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        // PAYMENT STATUS
        [Required]
        [StringLength(30)]
        public string PaymentStatus { get; set; } = "Unpaid";

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAtUtc { get; set; }
    }
} 