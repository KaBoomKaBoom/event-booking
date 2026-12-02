namespace EventBooking.CatalogIdentity.Application.Abstractions;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
