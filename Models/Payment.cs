using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Clutchova.Models
{
    public class Payment
    {
        public int Id { get; set; }

        // ==========================================
        // BOOKING RELATIONSHIP
        // ==========================================

        [Required]
        public int BookingId { get; set; }

        public Booking? Booking { get; set; }

        // ==========================================
        // PAYMENT PROVIDER
        // ==========================================

        [Required]
        [StringLength(30)]
        public string Provider { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string PaymentReference { get; set; } = string.Empty;

        // ==========================================
        // PAYMENT AMOUNTS
        // ==========================================

        [Range(typeof(decimal), "0.01", "9999999999999999")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal BookingAmountZar { get; set; }

        [Range(typeof(decimal), "0.01", "9999999999999999")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal AmountCharged { get; set; }

        [Required]
        [StringLength(3)]
        public string Currency { get; set; } = "ZAR";

        // ==========================================
        // EXCHANGE RATE SNAPSHOT
        // ==========================================

        [Column(TypeName = "decimal(18,6)")]
        public decimal? ExchangeRateZarPerUsd { get; set; }

        public DateTime? ExchangeRateDate { get; set; }

        // ==========================================
        // CLUTCHOVA COMMISSION ALLOCATION
        // ==========================================

        [Column(TypeName = "decimal(18,2)")]
        public decimal PlatformCommissionZar { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal OwnerShareZar { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PartnerShareZar { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CoachEarningsZar { get; set; }

        // ==========================================
        // PAYMENT STATUS
        // ==========================================

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        // ==========================================
        // PAYOUT TRACKING
        // ==========================================

        [Required]
        [StringLength(30)]
        public string CoachPayoutStatus { get; set; } = "NotEligible";

        [Required]
        [StringLength(30)]
        public string OwnerPayoutStatus { get; set; } = "Unpaid";

        [Required]
        [StringLength(30)]
        public string PartnerPayoutStatus { get; set; } = "Unpaid";

        // ==========================================
        // PAYMENT TIMESTAMPS
        // ==========================================

        public DateTime CreatedAtUtc { get; set; }
            = DateTime.UtcNow;

        public DateTime? PaidAtUtc { get; set; }

        public DateTime? CoachPaidAtUtc { get; set; }

        public DateTime? OwnerPaidAtUtc { get; set; }

        public DateTime? PartnerPaidAtUtc { get; set; }
    }
} 