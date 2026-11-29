namespace Domain.Users;

/// <summary>
/// Application roles. The numeric values are persisted in
/// <c>DomainUsers.Role</c>, so they must never be renumbered.
/// </summary>
public enum UserRole
{
    /// <summary>End customer who creates shipments (default for self-registration).</summary>
    Customer = 0,

    /// <summary>Operations staff who dispatch shipments and manage fleet data.</summary>
    Dispatcher = 1,

    Admin = 2,

    /// <summary>Seeded system owner. Never assignable through the API.</summary>
    SuperAdmin = 3
}
