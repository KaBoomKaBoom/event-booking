namespace EventBooking.CatalogIdentity.Infrastructure.Persistence;

/// <summary>Persistence-only join row for Festival-to-Event composite membership (FR-10).</summary>
public sealed class FestivalItemRow
{
    public Guid Id { get; set; }
    public Guid FestivalId { get; set; }
    public Guid EventId { get; set; }
}
