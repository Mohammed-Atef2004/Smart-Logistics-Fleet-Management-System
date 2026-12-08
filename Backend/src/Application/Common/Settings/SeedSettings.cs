namespace Application.Common.Settings;

/// <summary>
/// Opt-in startup seeding. Disabled by default so a normal deployment never
/// creates accounts on its own; docker-compose enables it for demo runs and
/// supplies the SuperAdmin password through an environment variable.
/// </summary>
public sealed class SeedSettings
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }

    public SuperAdminSeedSettings SuperAdmin { get; set; } = new();
}

public sealed class SuperAdminSeedSettings
{
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = "System";
    public string LastName { get; set; } = "Administrator";
}
