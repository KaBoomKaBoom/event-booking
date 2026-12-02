using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Domain.Common;
using EventBooking.CatalogIdentity.Domain.Events;
using EventBooking.CatalogIdentity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

/// <summary>
/// Startup-only bootstrap: there is no self-service path to Administrator (CLAUDE.md FR-05 is Could
/// priority and only organizer approval is implemented in this slice), so without this seeder no
/// account could ever approve an organizer. Also seeds the "one published general-admission event"
/// called for by docs/implementation/15-implementation-roadmap.md step 3. Runs only when
/// <c>Seed:AdminEmail</c>/<c>Seed:AdminPassword</c> are configured, and only if that account does not
/// already exist, so it is a no-op in an environment that has not opted in.
/// </summary>
public static class CatalogDataSeeder
{
    public static async Task SeedAsync(CatalogDbContext dbContext, IConfiguration configuration, IPasswordHasher passwordHasher, CancellationToken cancellationToken = default)
    {
        var adminEmail = configuration["Seed:AdminEmail"];
        var adminPassword = configuration["Seed:AdminPassword"];
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            return;
        }

        var normalizedAdminEmail = adminEmail.Trim().ToLowerInvariant();
        if (await dbContext.Users.AnyAsync(u => u.NormalizedEmail == normalizedAdminEmail, cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;

        var admin = User.Register(normalizedAdminEmail, passwordHasher.Hash(adminPassword), "Seed Administrator", now);
        admin.PromoteToAdministrator();
        dbContext.Users.Add(admin);

        var organizer = User.Register("seed.organizer@example.com", passwordHasher.Hash(adminPassword), "Seed Organizer", now);
        organizer.ApproveOrganizer();
        dbContext.Users.Add(organizer);

        var seededEvent = EventDirector.BuildGeneralAdmissionEvent(
            new EventBuilder(),
            organizer.Id,
            title: "Seed Community Concert",
            description: "Seeded general-admission event for first-run manual verification.",
            venue: "Seed Community Hall",
            category: "Music",
            city: "Seed City",
            startsAt: now.AddDays(14),
            endsAt: now.AddDays(14).AddHours(3),
            ticketTypeName: "General Admission",
            ticketPrice: new Money(25.00m, "USD"),
            capacity: 200,
            now: now);
        seededEvent.Publish(now);
        dbContext.Events.Add(seededEvent);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
