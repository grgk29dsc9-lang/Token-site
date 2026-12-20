using System.ComponentModel.DataAnnotations;

namespace Clutchova.ViewModels
{
    public class CreateBookingViewModel
    {
        [Required]
        public int CoachProfileId { get; set; }

        [Required]
        public int SpecializationId { get; set; }

        [Required(ErrorMessage = "Please select a session date.")]
        [DataType(DataType.Date)]
        public DateTime SessionDate { get; set; }

        [Required(ErrorMessage = "Please select a session time.")]
        public TimeSpan SessionTime { get; set; }

        [Range(30, 180)]
        public int DurationMinutes { get; set; } = 60;

        [StringLength(1000)]
        public string? PlayerMessage { get; set; }
    }
} 