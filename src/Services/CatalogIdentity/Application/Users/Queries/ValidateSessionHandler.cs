using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Users.Queries;

/// <summary>Same hash/lookup logic as <c>SessionCookieAuthenticationHandler</c>, exposed over internal REST for the Gateway.</summary>
public sealed class ValidateSessionHandler(
    ISessionRepository sessionRepository, IUserRepository userRepository, IOpaqueTokenGenerator tokenGenerator, IClock clock)
{
    public async Task<SessionValidationResult> HandleAsync(ValidateSessionQuery query, CancellationToken cancellationToken)
    {
        var hash = tokenGenerator.Hash(query.RawSessionToken);
        var session = await sessionRepository.GetByTokenHashAsync(hash, cancellationToken);
        if (session is null || !session.IsValid(clock.UtcNow))
        {
            return new SessionValidationResult(false, null, null, null);
        }

        var user = await userRepository.GetByIdAsync(session.UserId, cancellationToken);
        if (user is null || !user.IsActive())
        {
            return new SessionValidationResult(false, null, null, null);
        }

        return new SessionValidationResult(true, user.Id, user.Role.ToString(), user.Status.ToString());
    }
}
