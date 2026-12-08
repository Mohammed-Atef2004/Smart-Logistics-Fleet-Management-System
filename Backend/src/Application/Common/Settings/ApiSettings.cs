namespace Application.Common.Settings;

public sealed class ApiSettings
{
    public const string SectionName = "ApiSettings";

    /// <summary>Public base URL of the API itself.</summary>
    public string BaseUrl { get; init; } = "https://localhost:7163";

    /// <summary>
    /// Public base URL of the Angular client. Account emails link here so the
    /// confirmation/reset flow lands on the real UI instead of an API
    /// endpoint that only returns plain text.
    /// </summary>
    public string ClientBaseUrl { get; init; } = "http://localhost:4200";
}
