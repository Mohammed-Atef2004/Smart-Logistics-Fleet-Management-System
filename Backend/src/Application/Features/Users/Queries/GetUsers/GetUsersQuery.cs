namespace Application.Features.Users.Queries.GetUsers;

/// <summary>
/// Paged, searchable user directory for the admin screen. <paramref name="Role"/>
/// and <paramref name="Status"/> accept friendly strings (for example
/// "Dispatcher" and "Active"); null/empty means no filter.
/// </summary>
public sealed record GetUsersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    string? Role = null,
    string? Status = null)
    : IRequest<Result<PagedResult<AdminUserDto>>>;
