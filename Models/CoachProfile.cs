using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Clutchova.Models
{
    public class CoachProfile
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public IdentityUser? User { get; set; }

        [Required]
        [StringLength(50)]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Game { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Bio { get; set; } = string.Empty;

        [StringLength(100)]
        public string Experience { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        [Range(0, 10000)]
        public decimal HourlyRate { get; set; }

        public bool IsApproved { get; set; } = false;

        public bool IsAvailable { get; set; } = false;

        // ADMIN MANAGEMENT

        public bool IsSuspended { get; set; } = false;

        public bool IsListed { get; set; } = true;

        public string ApplicationStatus { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public ICollection<CoachProfileSpecialization>
            Specializations
        { get; set; }
            = new List<CoachProfileSpecialization>();
    }
} 