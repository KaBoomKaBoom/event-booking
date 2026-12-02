using EventBooking.BuildingBlocks.Contracts;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Users;

namespace EventBooking.CatalogIdentity.Application.Users.Commands;

public sealed class RegisterUserHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    INotificationOutboxWriter outboxWriter,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<RegisterUserResult> HandleAsync(RegisterUserCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Email) || !command.Email.Contains('@'))
        {
            throw new ConflictException("A valid email address is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
        {
            throw new ConflictException("Password must be at least 8 characters.");
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var existing = await userRepository.GetByNormalizedEmailAsync(normalizedEmail, cancellationToken);
        if (existing is not null)
        {
            throw new ConflictException("An account with this email already exists.");
        }

        var now = clock.UtcNow;
        var passwordHash = passwordHasher.Hash(command.Password);
        var user = User.Register(normalizedEmail, passwordHash, command.DisplayName, now);

        await userRepository.AddAsync(user, cancellationToken);

        var payload = new UserRegisteredPayload(
            user.Id,
            user.NormalizedEmail,
            user.DisplayName,
            new NotificationPreferencesSnapshot(EmailEnabled: true, SmsEnabled: false, PushEnabled: false));

        outboxWriter.Enqueue(
            NotificationMessageTypes.UserRegistered,
            version: 1,
            payload,
            command.CorrelationId,
            idempotencyKey: $"user-registered:{user.Id}");

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new RegisterUserResult(user.Id);
    }
}
