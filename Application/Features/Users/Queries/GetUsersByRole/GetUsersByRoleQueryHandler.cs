using Domain.Users;
using Domain.Users.Errors;

namespace Application.Features.Users.Queries.GetUsersByRole
{
    public sealed class GetUsersByRoleQueryHandler : IRequestHandler<GetUsersByRoleQuery, Result<List<GetUsersByRoleResponse>>>
    {
        private readonly IUserRepository _userRepository;
        private readonly IMapper _mapper;

        public GetUsersByRoleQueryHandler(IUserRepository userRepository, IMapper mapper)
        {
            _userRepository = userRepository;
            _mapper = mapper;
        }

        public async Task<Result<List<GetUsersByRoleResponse>>> Handle(GetUsersByRoleQuery query, CancellationToken ct)
        {
            if (!Enum.TryParse<UserRole>(query.Role, ignoreCase: true, out var role)
                || !Enum.IsDefined(role))
            {
                return Result<List<GetUsersByRoleResponse>>.Failure(RulesErrors.InvalidRole);
            }

            var users = await _userRepository.GetByRoleAsync(role, ct);
            var response = _mapper.Map<List<GetUsersByRoleResponse>>(users);

            return Result<List<GetUsersByRoleResponse>>.Success(response);
        }
    }
}
