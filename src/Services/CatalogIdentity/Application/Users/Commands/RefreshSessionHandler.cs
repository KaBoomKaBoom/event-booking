using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed class RefreshSessionHandler(
    IUserRepository userRepository,
    ISessionRepository sessionRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IOpaqueTokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<RefreshSessionResult> HandleAsync(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var hash = tokenGenerator.Hash(command.RefreshRawToken);
        var existing = await refreshTokenRepository.GetByTokenHashAsync(hash, cancellationToken);

        if (existing is null)
        {
            throw new AuthenticationFailedException("Refresh session is invalid or has expired.");
        }

        // Reuse detection: a token that was already rotated or revoked being presented again indicates
        // theft/replay. Revoke the whole family so every descendant token stops working.
        if (!existing.IsValid(now))
        {
            await refreshTokenRepository.RevokeFamilyAsync(existing.FamilyId, now, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationFailedException("Refresh session is invalid or has expired.");
        }

        var user = await userRepository.GetByIdAsync(existing.UserId, cancellationToken);
        if (user is null || !user.IsActive())
        {
            throw new AuthenticationFailedException("Refresh session is invalid or has expired.");
        }

        var (refreshRaw, refreshHash) = tokenGenerator.Generate();
        var rotated = existing.IssueRotated(refreshHash, now, AuthPolicy.RefreshLifetime);
        existing.MarkRotated(rotated.Id, now);
        await refreshTokenRepository.AddAsync(rotated, cancellationToken);

        var (sessionRaw, sessionHash) = tokenGenerator.Generate();
        var session = Session.Create(user.Id, sessionHash, now, AuthPolicy.SessionLifetime);
        await sessionRepository.AddAsync(session, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RefreshSessionResult(
            user.Id,
            user.Role.ToString(),
            sessionRaw,
            session.ExpiresAt,
            refreshRaw,
            rotated.ExpiresAt);
    }
}
