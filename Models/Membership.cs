
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace Clutchova.Models
{
    public class Membership
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [ForeignKey(nameof(UserId))]
        public IdentityUser? User { get; set; }

        [Required]
        public string Plan { get; set; } = "Rookie";

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        // PayPal conversion details.
        // These are nullable because Paystack payments
        // and older membership records may not use them.

        [Column(TypeName = "decimal(18,2)")]
        public decimal? PayPalAmountUsd { get; set; }

        [Column(TypeName = "decimal(18,6)")]
        public decimal? ExchangeRateZarPerUsd { get; set; }

        public DateTime? ExchangeRateDate { get; set; }

        public DateTime StartDate { get; set; }
            = DateTime.UtcNow;

        public DateTime? ExpiryDate { get; set; }

        public bool IsActive { get; set; } = false;

        public string PaymentStatus { get; set; } = "Pending";

        public string? PaymentReference { get; set; }

        public string? PaymentProvider { get; set; }
    }
}
 