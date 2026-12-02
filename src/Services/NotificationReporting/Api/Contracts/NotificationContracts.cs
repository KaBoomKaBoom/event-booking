namespace EventBooking.NotificationReporting.Api.Contracts;

public sealed record PreferencesResponse(Guid UserId, string EmailAddress, string? PhoneNumber, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);

public sealed record UpdatePreferencesRequest(bool SmsEnabled, bool PushEnabled, string? PhoneNumber);
