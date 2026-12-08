namespace Application.Features.Users.Queries.GetUsers;

/// <summary>
/// Read model for the admin user directory. Flattened to primitives so the
/// API contract does not leak domain value objects.
/// </summary>
public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string Username,
    string FullName,
    string Role,
    bool IsActive,
    bool IsEmailConfirmed,
    bool IsDeleted,
    DateTime RegisteredAt,
    DateTime? LastLoginAt);
