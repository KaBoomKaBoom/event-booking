using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

/// <summary>Design-time only: lets `dotnet ef migrations add` build the model without a running Postgres.</summary>
public sealed class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<CatalogDbContext>();
        builder.UseNpgsql("Host=localhost;Database=catalog_identity;Username=design_time;Password=design_time");
        return new CatalogDbContext(builder.Options);
    }
}
