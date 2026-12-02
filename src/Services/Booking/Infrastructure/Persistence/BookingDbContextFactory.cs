using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventBooking.Booking.Infrastructure.Persistence;

/// <summary>Lets `dotnet ef migrations add` build the model without a live database or the Api host.</summary>
public sealed class BookingDbContextFactory : IDesignTimeDbContextFactory<BookingDbContext>
{
    public BookingDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<BookingDbContext>();
        builder.UseNpgsql("Host=localhost;Database=booking;Username=design_time;Password=design_time");
        return new BookingDbContext(builder.Options);
    }
}
