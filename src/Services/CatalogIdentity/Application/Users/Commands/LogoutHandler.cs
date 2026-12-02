using EventBooking.CatalogIdentity.Application.Abstractions;

namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed class LogoutHandler(
    ISessionRepository sessionRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IOpaqueTokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        if (!string.IsNullOrEmpty(command.SessionRawToken))
        {
            var session = await sessionRepository.GetByTokenHashAsync(tokenGenerator.Hash(command.SessionRawToken), cancellationToken);
            session?.Revoke(now);
        }

        if (!string.IsNullOrEmpty(command.RefreshRawToken))
        {
            var refreshToken = await refreshTokenRepository.GetByTokenHashAsync(tokenGenerator.Hash(command.RefreshRawToken), cancellationToken);
            if (refreshToken is not null)
            {
                await refreshTokenRepository.RevokeFamilyAsync(refreshToken.FamilyId, now, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
