namespace EventBooking.NotificationReporting.Api.Contracts;

public sealed record PreferencesResponse(Guid UserId, string EmailAddress, string? PhoneNumber, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);

public sealed record UpdatePreferencesRequest(bool SmsEnabled, bool PushEnabled, string? PhoneNumber);

public sealed record NotificationSummaryResponse(Guid NotificationId, string Subject, string Body, bool IsRead, DateTimeOffset DeliveredAt);

public sealed record UnreadCountResponse(int UnreadCount);
