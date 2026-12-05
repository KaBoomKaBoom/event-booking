using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Application.Common;
using EventBooking.NotificationReporting.Domain.Notifications;

namespace EventBooking.NotificationReporting.Application.Preferences;

public sealed record PreferencesDto(Guid UserId, string EmailAddress, string? PhoneNumber, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);

public sealed record GetPreferencesQuery(Guid UserId);

public sealed class GetPreferencesHandler(INotificationPreferencesRepository repository, ICatalogUserClient catalogUserClient)
{
    public async Task<PreferencesDto> HandleAsync(GetPreferencesQuery query, CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUserIdAsync(query.UserId, cancellationToken);
        if (preferences is null)
        {
            var user = await catalogUserClient.GetUserAsync(query.UserId, cancellationToken)
                ?? throw new ResourceNotFoundException("User not found.");

            preferences = NotificationPreferences.CreateDefault(query.UserId, user.Email);
            await repository.AddAsync(preferences, cancellationToken);
        }

        return ToDto(preferences);
    }

    internal static PreferencesDto ToDto(NotificationPreferences preferences) =>
        new(preferences.UserId, preferences.EmailAddress, preferences.PhoneNumber, true, preferences.SmsEnabled, preferences.PushEnabled);
}

public sealed record UpdatePreferencesCommand(Guid UserId, bool SmsEnabled, bool PushEnabled, string? PhoneNumber);

public sealed class UpdatePreferencesHandler(INotificationPreferencesRepository repository, ICatalogUserClient catalogUserClient, IUnitOfWork unitOfWork)
{
    public async Task<PreferencesDto> HandleAsync(UpdatePreferencesCommand command, CancellationToken cancellationToken)
    {
        var preferences = await repository.GetByUserIdAsync(command.UserId, cancellationToken);
        if (preferences is null)
        {
            var user = await catalogUserClient.GetUserAsync(command.UserId, cancellationToken)
                ?? throw new ResourceNotFoundException("User not found.");

            preferences = NotificationPreferences.CreateDefault(command.UserId, user.Email);
            await repository.AddAsync(preferences, cancellationToken);
        }

        var resultingPhoneNumber = command.PhoneNumber ?? preferences.PhoneNumber;
        if (command.SmsEnabled && string.IsNullOrWhiteSpace(resultingPhoneNumber))
        {
            throw new ValidationFailedException("A phone number is required to enable SMS notifications.");
        }

        preferences.UpdateChannelPreferences(command.SmsEnabled, command.PushEnabled);
        if (command.PhoneNumber is not null)
        {
            preferences.UpdateContact(preferences.EmailAddress, command.PhoneNumber);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return GetPreferencesHandler.ToDto(preferences);
    }
}
