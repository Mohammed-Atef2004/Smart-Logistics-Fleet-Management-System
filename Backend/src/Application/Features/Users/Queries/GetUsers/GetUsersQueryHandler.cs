using Domain.SharedKernel;
using Domain.Users;
using Domain.Users.Errors;

namespace Application.Features.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler
    : IRequestHandler<GetUsersQuery, Result<PagedResult<AdminUserDto>>>
{
    private readonly IUserRepository _userRepository;

    public GetUsersQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<Result<PagedResult<AdminUserDto>>> Handle(
        GetUsersQuery request,
        CancellationToken ct)
    {
        var page = PaginationRequest.Create(request.PageNumber, request.PageSize);

        UserRole? role = null;
        if (!string.IsNullOrWhiteSpace(request.Role)
            && !request.Role.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            if (!Enum.TryParse<UserRole>(request.Role, ignoreCase: true, out var parsedRole)
                || !Enum.IsDefined(parsedRole))
            {
                return Result<PagedResult<AdminUserDto>>.Failure(RulesErrors.InvalidRole);
            }

            role = parsedRole;
        }

        bool? isActive;
        bool? isDeleted;
        switch ((request.Status ?? "All").Trim().ToLowerInvariant())
        {
            case "":
            case "all":
                isActive = null;
                isDeleted = false;
                break;
            case "active":
                isActive = true;
                isDeleted = false;
                break;
            case "inactive":
                isActive = false;
                isDeleted = false;
                break;
            case "deleted":
                isActive = null;
                isDeleted = true;
                break;
            default:
                return Result<PagedResult<AdminUserDto>>.Failure(new Error(
                    "User.Filter.InvalidStatus",
                    "Status must be one of: All, Active, Inactive, Deleted."));
        }

        var (items, totalCount) = await _userRepository.GetPagedAsync(
            page.PageNumber,
            page.PageSize,
            request.Search,
            role,
            isActive,
            isDeleted,
            ct);

        var dtos = items
            .Select(u => new AdminUserDto(
                u.Id,
                u.Email.Value,
                u.Username.Value,
                u.FullName.DisplayName,
                u.Role.ToString(),
                u.IsActive,
                u.IsEmailConfirmed,
                u.IsDeleted,
                u.RegisteredAt,
                u.LastLoginAt))
            .ToList();

        return Result<PagedResult<AdminUserDto>>.Success(new PagedResult<AdminUserDto>(
            dtos,
            page.PageNumber,
            page.PageSize,
            totalCount));
    }
}
