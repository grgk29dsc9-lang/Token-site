using System.ComponentModel.DataAnnotations;

namespace Clutchova.Models
{
    public class CoachingSpecialization
    {
        public int Id { get; set; }

        public int CoachingCategoryId { get; set; }

        public CoachingCategory? CoachingCategory
        {
            get;
            set;
        }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
} 