namespace EventBooking.CatalogIdentity.Domain.Events;

/// <summary>Prototype pattern: a safe, independent deep copy. See docs/implementation/17-design-patterns.md #2.</summary>
public interface IPrototype<out T>
{
    T Clone();
}
