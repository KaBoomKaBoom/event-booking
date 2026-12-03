using EventBooking.Booking.Domain.Bookings;
using EventBooking.Booking.Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.Booking.Infrastructure.Persistence;

/// <summary>Booking's own private PostgreSQL database (CLAUDE.md "database-per-service").</summary>
public sealed class BookingDbContext(DbContextOptions<BookingDbContext> options) : DbContext(options)
{
    public DbSet<InventoryBucket> InventoryBuckets => Set<InventoryBucket>();
    public DbSet<BookingOrder> Bookings => Set<BookingOrder>();
    public DbSet<NotificationOutboxRow> NotificationOutbox => Set<NotificationOutboxRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryBucket>(cfg =>
        {
            cfg.ToTable("inventory_buckets");
            cfg.HasKey(b => b.Id);
            cfg.HasIndex(b => new { b.EventId, b.TicketTypeId }).IsUnique();
            cfg.Property(b => b.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<BookingOrder>(cfg =>
        {
            cfg.ToTable("bookings");
            cfg.HasKey(b => b.Id);
            cfg.Property(b => b.Version).IsConcurrencyToken();
            cfg.Property(b => b.PromoCode).HasMaxLength(64);

            cfg.ComplexProperty(b => b.Total, money =>
            {
                money.IsRequired(false);
                money.Property(m => m.Amount).HasColumnName("total_amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("total_currency").HasMaxLength(3);
            });

            cfg.HasMany(b => b.Items)
                .WithOne()
                .HasForeignKey(i => i.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            cfg.HasMany(b => b.Tickets)
                .WithOne()
                .HasForeignKey(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BookingItem>(cfg =>
        {
            cfg.ToTable("booking_items");
            cfg.HasKey(i => i.Id);
            cfg.ComplexProperty(i => i.UnitPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("unit_price_amount").HasColumnType("decimal(18,2)");
                money.Property(m => m.Currency).HasColumnName("unit_price_currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<Ticket>(cfg =>
        {
            cfg.ToTable("tickets");
            cfg.HasKey(t => t.Id);
            cfg.Property(t => t.QrCode).IsRequired().HasMaxLength(64);
            cfg.HasIndex(t => t.QrCode).IsUnique();
        });

        modelBuilder.Entity<NotificationOutboxRow>(cfg =>
        {
            cfg.ToTable("notification_outbox");
            cfg.HasKey(o => o.Id);
        });
    }
}
