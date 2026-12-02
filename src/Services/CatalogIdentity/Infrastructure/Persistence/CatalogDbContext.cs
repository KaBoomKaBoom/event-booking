using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Festivals;
using EventBooking.CatalogIdentity.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

/// <summary>
/// The only database Catalog & Identity may read or write (CLAUDE.md "database-per-service rule").
/// Entities use private constructors/setters; EF Core's backing-field convention writes through them
/// directly, so Domain never exposes a public mutation surface purely for persistence.
/// </summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<TicketType> TicketTypes => Set<TicketType>();
    public DbSet<Festival> Festivals => Set<Festival>();
    public DbSet<FestivalItemRow> FestivalItems => Set<FestivalItemRow>();
    public DbSet<NotificationOutboxRow> NotificationOutbox => Set<NotificationOutboxRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(cfg =>
        {
            cfg.ToTable("users");
            cfg.HasKey(u => u.Id);
            cfg.Property(u => u.NormalizedEmail).HasMaxLength(256).IsRequired();
            cfg.HasIndex(u => u.NormalizedEmail).IsUnique();
            cfg.Property(u => u.PasswordHash).IsRequired();
            cfg.Property(u => u.DisplayName).HasMaxLength(200).IsRequired();
            cfg.Property(u => u.Phone).HasMaxLength(32);
            cfg.Property(u => u.Role).HasConversion<string>().HasMaxLength(32);
            cfg.Property(u => u.Status).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<Session>(cfg =>
        {
            cfg.ToTable("sessions");
            cfg.HasKey(s => s.Id);
            cfg.Property(s => s.TokenHash).IsRequired();
            cfg.HasIndex(s => s.TokenHash).IsUnique();
            cfg.HasIndex(s => s.UserId);
        });

        modelBuilder.Entity<RefreshToken>(cfg =>
        {
            cfg.ToTable("refresh_tokens");
            cfg.HasKey(r => r.Id);
            cfg.Property(r => r.TokenHash).IsRequired();
            cfg.HasIndex(r => r.TokenHash).IsUnique();
            cfg.HasIndex(r => r.FamilyId);
            cfg.HasIndex(r => r.UserId);
        });

        modelBuilder.Entity<Event>(cfg =>
        {
            cfg.ToTable("events");
            cfg.HasKey(e => e.Id);
            cfg.Property(e => e.Title).HasMaxLength(200).IsRequired();
            cfg.Property(e => e.Description).IsRequired();
            cfg.Property(e => e.Venue).HasMaxLength(200).IsRequired();
            cfg.Property(e => e.Category).HasMaxLength(100).IsRequired();
            cfg.Property(e => e.City).HasMaxLength(100).IsRequired();
            cfg.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            cfg.Property(e => e.AdmissionMode).HasConversion<string>().HasMaxLength(32);
            cfg.HasIndex(e => e.OwnerId);
            cfg.HasIndex(e => e.Status);
            cfg.HasMany(typeof(TicketType), nameof(Event.TicketTypes))
                .WithOne()
                .HasForeignKey(nameof(TicketType.EventId))
                .OnDelete(DeleteBehavior.Cascade);
            cfg.Navigation(e => e.TicketTypes).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<TicketType>(cfg =>
        {
            cfg.ToTable("ticket_types");
            cfg.HasKey(t => t.Id);
            cfg.Property(t => t.Name).HasMaxLength(100).IsRequired();
            cfg.ComplexProperty(t => t.Price, price =>
            {
                price.Property(p => p.Amount).HasColumnName("price_amount").HasColumnType("decimal(18,2)");
                price.Property(p => p.Currency).HasColumnName("price_currency").HasMaxLength(3);
            });
        });

        modelBuilder.Entity<Festival>(cfg =>
        {
            // Festival inherits EventComponent in the domain model (Composite pattern), but that base
            // type is abstract and otherwise unmapped; detach it here so EF treats Festival as its own
            // root entity instead of inferring a TPH hierarchy from the CLR inheritance.
            cfg.HasBaseType((Type?)null);
            cfg.ToTable("festivals");
            cfg.HasKey(f => f.Id);
            cfg.Property(f => f.Title).HasMaxLength(200);
            cfg.Property(f => f.OwnerId);
            cfg.Property(f => f.CreatedAt);
            cfg.HasIndex(f => f.OwnerId);
            cfg.Ignore(f => f.Items);
            cfg.Ignore(f => f.Status);
        });

        modelBuilder.Entity<FestivalItemRow>(cfg =>
        {
            cfg.ToTable("festival_items");
            cfg.HasKey(i => i.Id);
            cfg.HasIndex(i => new { i.FestivalId, i.EventId }).IsUnique();
        });

        modelBuilder.Entity<NotificationOutboxRow>(cfg =>
        {
            cfg.ToTable("notification_outbox");
            cfg.HasKey(o => o.Id);
            cfg.Property(o => o.MessageType).HasMaxLength(100).IsRequired();
            cfg.Property(o => o.Producer).HasMaxLength(50).IsRequired();
            cfg.Property(o => o.IdempotencyKey).HasMaxLength(200).IsRequired();
            cfg.Property(o => o.PayloadJson).IsRequired();
            cfg.HasIndex(o => o.PublishedAt);
        });
    }
}
