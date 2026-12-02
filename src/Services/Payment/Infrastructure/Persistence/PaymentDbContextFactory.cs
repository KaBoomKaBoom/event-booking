using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventBooking.Payment.Infrastructure.Persistence;

/// <summary>Lets `dotnet ef migrations add` build the model without a live database or the Api host.</summary>
public sealed class PaymentDbContextFactory : IDesignTimeDbContextFactory<PaymentDbContext>
{
    public PaymentDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<PaymentDbContext>();
        builder.UseNpgsql("Host=localhost;Database=payment;Username=design_time;Password=design_time");
        return new PaymentDbContext(builder.Options);
    }
}
