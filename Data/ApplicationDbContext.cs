using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Clutchova.Models;

namespace Clutchova.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Membership> Memberships { get; set; }

        public DbSet<CoachProfile> CoachProfiles { get; set; }

        public DbSet<CoachProfileSpecialization>
            CoachProfileSpecializations
        { get; set; }

        public DbSet<Game> Games { get; set; }

        public DbSet<CoachingCategory> CoachingCategories
        {
            get;
            set;
        }

        public DbSet<CoachingSpecialization>
            CoachingSpecializations
        { get; set; }

        public DbSet<CoachApplication> CoachApplications
        {
            get;
            set;
        }

        public DbSet<Booking> Bookings { get; set; }

        // COACHING PAYMENTS
        public DbSet<Payment> Payments { get; set; }

        // MESSAGING
        public DbSet<Conversation> Conversations { get; set; }

        public DbSet<ChatMessage> ChatMessages { get; set; }

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // COACH PROFILE

            builder.Entity<CoachProfile>()
                .HasIndex(c => c.UserId)
                .IsUnique();

            // COACH PROFILE SPECIALIZATIONS

            builder.Entity<CoachProfileSpecialization>()
                .HasKey(cs => new
                {
                    cs.CoachProfileId,
                    cs.CoachingSpecializationId
                });

            builder.Entity<CoachProfileSpecialization>()
                .HasOne(cs => cs.CoachProfile)
                .WithMany(c => c.Specializations)
                .HasForeignKey(cs => cs.CoachProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CoachProfileSpecialization>()
                .HasOne(cs => cs.CoachingSpecialization)
                .WithMany()
                .HasForeignKey(cs => cs.CoachingSpecializationId)
                .OnDelete(DeleteBehavior.Restrict);

            // GAMES

            builder.Entity<Game>()
                .HasIndex(g => g.Name)
                .IsUnique();

            // COACHING CATEGORIES

            builder.Entity<CoachingCategory>()
                .HasIndex(c => new
                {
                    c.GameId,
                    c.Name
                })
                .IsUnique();

            // COACHING SPECIALIZATIONS

            builder.Entity<CoachingSpecialization>()
                .HasIndex(s => new
                {
                    s.CoachingCategoryId,
                    s.Name
                })
                .IsUnique();

            // COACH APPLICATIONS

            builder.Entity<CoachApplication>()
                .HasIndex(a => new
                {
                    a.UserId,
                    a.CoachingSpecializationId
                })
                .IsUnique();

            // BOOKINGS

            builder.Entity<Booking>()
                .HasOne(b => b.Player)
                .WithMany()
                .HasForeignKey(b => b.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Booking>()
                .HasOne(b => b.CoachProfile)
                .WithMany()
                .HasForeignKey(b => b.CoachProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Booking>()
                .HasOne(b => b.CoachingSpecialization)
                .WithMany()
                .HasForeignKey(b => b.CoachingSpecializationId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Booking>()
                .HasIndex(b => new
                {
                    b.CoachProfileId,
                    b.SessionStartUtc
                });

            builder.Entity<Booking>()
                .HasIndex(b => new
                {
                    b.PlayerId,
                    b.CreatedAtUtc
                });

            builder.Entity<Booking>()
                .Property(b => b.TotalPrice)
                .HasPrecision(18, 2);

            builder.Entity<Booking>()
                .Property(b => b.HourlyRate)
                .HasPrecision(18, 2);

            // COACHING PAYMENTS

            builder.Entity<Payment>()
                .HasOne(p => p.Booking)
                .WithMany()
                .HasForeignKey(p => p.BookingId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Payment>()
                .HasIndex(p => p.PaymentReference)
                .IsUnique();

            builder.Entity<Payment>()
                .HasIndex(p => new
                {
                    p.BookingId,
                    p.CreatedAtUtc
                });

            builder.Entity<Payment>()
                .Property(p => p.BookingAmountZar)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.AmountCharged)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.ExchangeRateZarPerUsd)
                .HasPrecision(18, 6);

            builder.Entity<Payment>()
                .Property(p => p.PlatformCommissionZar)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.OwnerShareZar)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.PartnerShareZar)
                .HasPrecision(18, 2);

            builder.Entity<Payment>()
                .Property(p => p.CoachEarningsZar)
                .HasPrecision(18, 2);

            // MESSAGING - CONVERSATIONS

            builder.Entity<Conversation>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(c => c.PlayerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Conversation>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(c => c.CoachId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Conversation>()
                .HasIndex(c => new
                {
                    c.PlayerId,
                    c.CoachId
                })
                .IsUnique();

            // MESSAGING - CHAT MESSAGES

            builder.Entity<Conversation>()
                .HasMany(c => c.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ChatMessage>()
                .HasOne<IdentityUser>()
                .WithMany()
                .HasForeignKey(m => m.SenderId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ChatMessage>()
                .HasIndex(m => new
                {
                    m.ConversationId,
                    m.SentAtUtc
                });

            // SEED DATA

            CoachingSeedData.Seed(builder);
        }
    }
}
