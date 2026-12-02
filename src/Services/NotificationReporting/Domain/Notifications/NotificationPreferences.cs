namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>Notification & Reporting's own copy of channel preferences and contact details (CLAUDE.md "owns notification preferences/contact copies"); Catalog remains the source of truth for the account itself.</summary>
public sealed class NotificationPreferences
{
    public Guid UserId { get; private init; }
    public string EmailAddress { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public bool SmsEnabled { get; private set; }
    public bool PushEnabled { get; private set; }

    private NotificationPreferences() { }

    public static NotificationPreferences CreateDefault(Guid userId, string emailAddress) => new()
    {
        UserId = userId,
        EmailAddress = emailAddress,
        SmsEnabled = false,
        PushEnabled = false,
    };

    /// <summary>Email is mandatory (CLAUDE.md) and so is not an updatable preference; only the opt-in channels are.</summary>
    public void UpdateChannelPreferences(bool smsEnabled, bool pushEnabled)
    {
        SmsEnabled = smsEnabled;
        PushEnabled = pushEnabled;
    }

    public void UpdateContact(string emailAddress, string? phoneNumber)
    {
        EmailAddress = emailAddress;
        PhoneNumber = phoneNumber;
    }
}
