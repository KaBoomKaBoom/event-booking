using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed class LoginHandler(
    IUserRepository userRepository,
    ISessionRepository sessionRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IPasswordHasher passwordHasher,
    IOpaqueTokenGenerator tokenGenerator,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<LoginResult> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);

        // Deliberately identical failure for "no such user" and "wrong password" (no user enumeration).
        if (user is null)
        {
            throw new AuthenticationFailedException();
        }

        if (user.IsLockedOut(now))
        {
            throw new AccountLockedOutException(user.LockoutUntil!.Value, now);
        }

        if (!user.IsActive())
        {
            throw new AuthenticationFailedException("This account is deactivated.");
        }

        if (!passwordHasher.Verify(command.Password, user.PasswordHash))
        {
            user.RecordFailedLogin(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationFailedException();
        }

        user.RecordSuccessfulLogin();

        var (sessionRaw, sessionHash) = tokenGenerator.Generate();
        var session = Session.Create(user.Id, sessionHash, now, AuthPolicy.SessionLifetime);
        await sessionRepository.AddAsync(session, cancellationToken);

        var (refreshRaw, refreshHash) = tokenGenerator.Generate();
        var refreshToken = RefreshToken.IssueNewFamily(user.Id, refreshHash, now, AuthPolicy.RefreshLifetime);
        await refreshTokenRepository.AddAsync(refreshToken, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new LoginResult(
            user.Id,
            user.Role.ToString(),
            sessionRaw,
            session.ExpiresAt,
            refreshRaw,
            refreshToken.ExpiresAt);
    }
}
