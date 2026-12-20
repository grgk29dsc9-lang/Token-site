using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Clutchova.Models
{
    public class CoachProfileSpecialization
    {
        public int CoachProfileId { get; set; }

        public CoachProfile? CoachProfile { get; set; }

        public int CoachingSpecializationId { get; set; }

        public CoachingSpecialization? CoachingSpecialization
        {
            get;
            set;
        }

        [Column(TypeName = "decimal(18,2)")]
        [Range(1, 10000)]
        public decimal HourlyRate { get; set; }

        public bool IsAvailable { get; set; } = false;

        public DateTime ApprovedAt { get; set; }
            = DateTime.UtcNow;
    }
} 