namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>Email is mandatory when a valid address exists (CLAUDE.md); Sms/Push are simulated and preference-controlled.</summary>
public enum NotificationChannel
{
    Email,
    Sms,
    Push,
}
