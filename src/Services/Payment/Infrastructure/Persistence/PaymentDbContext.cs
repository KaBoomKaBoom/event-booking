using EventBooking.Payment.Domain.Payments;
using EventBooking.Payment.Domain.Pricing;
using EventBooking.Payment.Domain.Promotions;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Payment.Infrastructure.Persistence;

/// <summary>
/// Payment's own private PostgreSQL database (CLAUDE.md "database-per-service"). Quote line items and
/// breakdown lines are immutable value-object snapshots, so they are stored as JSON columns rather than
/// relational child tables; <see cref="Repositories.EfQuoteRepository"/> owns the (de)serialization.
/// </summary>
public sealed class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
    public DbSet<PromoUsage> PromoUsages => Set<PromoUsage>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<PaymentTransaction> Payments => Set<PaymentTransaction>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<Receipt> Receipts => Set<Receipt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PromoCode>(cfg =>
        {
            cfg.ToTable("promo_codes");
            cfg.HasKey(p => p.Id);
            cfg.Property(p => p.NormalizedCode).IsRequired().HasMaxLength(64);
            cfg.HasIndex(p => p.NormalizedCode).IsUnique();
            cfg.ComplexProperty(p => p.FixedAmountValue, money =>
            {
                money.IsRequired(false);
                money.Property(m => m.Amount).HasColumnName("fixed_amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("fixed_amount_currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<PromoUsage>(cfg =>
        {
            cfg.ToTable("promo_usages");
            cfg.HasKey(u => u.Id);
            cfg.HasIndex(u => new { u.PromoCodeId, u.BookingId }).IsUnique();
        });

        modelBuilder.Entity<Quote>(cfg =>
        {
            cfg.ToTable("quotes");
            cfg.HasKey(q => q.Id);
            cfg.Ignore(q => q.Lines);
            cfg.Ignore(q => q.Breakdown);
            cfg.Property<string>("LinesJson").HasColumnName("lines_json").IsRequired();
            cfg.Property<string>("BreakdownJson").HasColumnName("breakdown_json").IsRequired();
            cfg.ComplexProperty(q => q.Total, money =>
            {
                money.Property(m => m.Amount).HasColumnName("total_amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("total_currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<PaymentTransaction>(cfg =>
        {
            cfg.ToTable("payments");
            cfg.HasKey(p => p.Id);
            cfg.Property(p => p.IdempotencyKey).IsRequired().HasMaxLength(200);
            cfg.HasIndex(p => p.IdempotencyKey).IsUnique();
            cfg.ComplexProperty(p => p.Amount, money =>
            {
                money.Property(m => m.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<Refund>(cfg =>
        {
            cfg.ToTable("refunds");
            cfg.HasKey(r => r.Id);
            cfg.Property(r => r.IdempotencyKey).IsRequired().HasMaxLength(200);
            cfg.HasIndex(r => r.IdempotencyKey).IsUnique();
            cfg.ComplexProperty(r => r.Amount, money =>
            {
                money.Property(m => m.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<Receipt>(cfg =>
        {
            cfg.ToTable("receipts");
            cfg.HasKey(r => r.Id);
            cfg.Property(r => r.ReceiptNumber).IsRequired().HasMaxLength(64);
            cfg.HasIndex(r => r.ReceiptNumber).IsUnique();
            cfg.Property(r => r.FormattedLines).IsRequired();
            cfg.ComplexProperty(r => r.Amount, money =>
            {
                money.Property(m => m.Amount).HasColumnName("amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("currency").HasMaxLength(3);
            });
        });
    }
}
