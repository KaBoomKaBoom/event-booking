namespace EventBooking.NotificationReporting.Domain.Notifications;

/// <summary>Channel-neutral text built by the Application layer from a consumed message's payload; the Factory Method below shapes it per channel.</summary>
public sealed record NotificationContent(string Subject, string Body);
