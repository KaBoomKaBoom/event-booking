using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Domain.Reporting;
using Microsoft.EntityFrameworkCore;

namespace EventBooking.NotificationReporting.Infrastructure.Persistence;

/// <summary>Notification & Reporting's own private PostgreSQL database (CLAUDE.md "database-per-service").</summary>
public sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    public DbSet<NotificationPreferences> Preferences => Set<NotificationPreferences>();
    public DbSet<NotificationDelivery> Deliveries => Set<NotificationDelivery>();
    public DbSet<ProcessedNotificationMessage> ProcessedMessages => Set<ProcessedNotificationMessage>();
    public DbSet<SalesProjection> SalesProjections => Set<SalesProjection>();
    public DbSet<AttendanceProjection> AttendanceProjections => Set<AttendanceProjection>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NotificationPreferences>(cfg =>
        {
            cfg.ToTable("notification_preferences");
            cfg.HasKey(p => p.UserId);
        });

        modelBuilder.Entity<NotificationDelivery>(cfg =>
        {
            cfg.ToTable("notification_deliveries");
            cfg.HasKey(d => d.Id);
            cfg.HasIndex(d => new { d.SourceMessageId, d.Channel });
            cfg.HasIndex(d => new { d.RecipientUserId, d.Channel, d.IsRead });
        });

        modelBuilder.Entity<ProcessedNotificationMessage>(cfg =>
        {
            cfg.ToTable("processed_notification_messages");
            cfg.HasKey(m => m.MessageId);
        });

        modelBuilder.Entity<SalesProjection>(cfg =>
        {
            cfg.ToTable("sales_projections");
            cfg.HasKey(p => new { p.EventId, p.TicketTypeId });
        });

        modelBuilder.Entity<AttendanceProjection>(cfg =>
        {
            cfg.ToTable("attendance_projections");
            cfg.HasKey(p => new { p.EventId, p.TicketTypeId });
        });
    }
}
