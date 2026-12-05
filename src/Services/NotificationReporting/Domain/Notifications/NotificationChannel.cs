namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>
/// Email is mandatory when a valid address exists (CLAUDE.md); Sms/Push are simulated and
/// preference-controlled. InApp is also mandatory, like Email (derived decision, not source-defined):
/// it backs the in-app notification inbox and is never gated by preferences.
/// </summary>
public enum NotificationChannel
{
    Email,
    Sms,
    Push,
    InApp,
}
