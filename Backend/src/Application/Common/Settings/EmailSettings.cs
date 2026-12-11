namespace Application.Common.Settings;

public sealed class EmailSettings
{
    public const string SectionName = "EmailSettings";

    /// <summary>
    /// <c>Smtp</c> (default) sends real mail. <c>Console</c> logs the message
    /// body, including the confirmation/reset link, and reports success
    /// without needing SMTP credentials. Use Console for local development and
    /// demos; never in production.
    /// </summary>
    public string DeliveryMode { get; set; } = "Smtp";

    /// <summary>
    /// <c>true</c> when mail is only written to the log (Console/Log), i.e. no
    /// real inbox receives anything. Account flows use this to auto-confirm
    /// new registrations instead of pointing users at a mailbox they cannot
    /// open.
    /// </summary>
    public bool IsConsoleDelivery =>
        string.Equals(DeliveryMode, "Console", StringComparison.OrdinalIgnoreCase)
        || string.Equals(DeliveryMode, "Log", StringComparison.OrdinalIgnoreCase);

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Host { get; set; } = "smtp.gmail.com";
    public int Port { get; set; } = 587;
}
