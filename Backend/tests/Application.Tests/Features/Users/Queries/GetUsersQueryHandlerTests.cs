using Application.Features.Users.Queries.GetUsers;
using Application.Tests.Fakes;
using Domain.Users;
using Domain.Users.Errors;
using Domain.Users.ValueObjects;
using FluentAssertions;

namespace Application.Tests.Features.Users.Queries;

public class GetUsersQueryHandlerTests
{
    private readonly FakeUserRepository _repo = new();
    private readonly GetUsersQueryHandler _handler;
    private readonly User _alice;
    private readonly User _bob;

    public GetUsersQueryHandlerTests()
    {
        _handler = new GetUsersQueryHandler(_repo);

        _alice = User.Create(
            "identity-alice",
            Email.Create("alice@example.com").Value,
            Username.Create("alice").Value,
            "Alice", "Anderson", false, false, UserRole.Customer).Value;

        _bob = User.Create(
            "identity-bob",
            Email.Create("bob@example.com").Value,
            Username.Create("bob").Value,
            "Bob", "Brown", false, false, UserRole.Dispatcher).Value;

        _repo.AddAsync(_alice).GetAwaiter().GetResult();
        _repo.AddAsync(_bob).GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Handle_Defaults_Should_Return_NonDeleted_Users()
    {
        var result = await _handler.Handle(new GetUsersQuery(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.TotalCount.Should().Be(2);
        result.Value.Items.Should().HaveCount(2);
        result.Value.Items.Should().OnlyContain(u => !u.IsDeleted);
    }

    [Fact]
    public async Task Handle_Search_Should_Match_Email_Username_And_FullName()
    {
        var byEmail = await _handler.Handle(new GetUsersQuery(Search: "alice@"), CancellationToken.None);
        byEmail.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_alice.Id);

        var byUsername = await _handler.Handle(new GetUsersQuery(Search: "bob"), CancellationToken.None);
        byUsername.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_bob.Id);

        var byFullName = await _handler.Handle(new GetUsersQuery(Search: "Anderson"), CancellationToken.None);
        byFullName.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_alice.Id);
    }

    [Fact]
    public async Task Handle_RoleFilter_Should_Return_Only_That_Role()
    {
        var result = await _handler.Handle(
            new GetUsersQuery(Role: "Dispatcher"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_bob.Id);
    }

    [Fact]
    public async Task Handle_InvalidRole_Should_Fail()
    {
        var result = await _handler.Handle(
            new GetUsersQuery(Role: "Wizard"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(RulesErrors.InvalidRole);
    }

    [Fact]
    public async Task Handle_InvalidStatus_Should_Fail()
    {
        var result = await _handler.Handle(
            new GetUsersQuery(Status: "Sleeping"), CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("User.Filter.InvalidStatus");
    }

    [Fact]
    public async Task Handle_InactiveFilter_Should_Exclude_Active_Users()
    {
        _alice.Deactivate("policy violation");

        var result = await _handler.Handle(
            new GetUsersQuery(Status: "Inactive"), CancellationToken.None);

        result.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_alice.Id);
    }

    [Fact]
    public async Task Handle_DeletedFilter_Should_Return_SoftDeleted_Users()
    {
        _alice.Delete();

        var all = await _handler.Handle(new GetUsersQuery(), CancellationToken.None);
        all.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_bob.Id);

        var deleted = await _handler.Handle(
            new GetUsersQuery(Status: "Deleted"), CancellationToken.None);
        deleted.Value.Items.Should().ContainSingle().Which.Id.Should().Be(_alice.Id);
        deleted.Value.Items[0].IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Pagination_Should_Return_Metadata()
    {
        var result = await _handler.Handle(
            new GetUsersQuery(PageNumber: 1, PageSize: 1), CancellationToken.None);

        result.Value.Items.Should().ContainSingle();
        result.Value.PageNumber.Should().Be(1);
        result.Value.PageSize.Should().Be(1);
        result.Value.TotalCount.Should().Be(2);
        result.Value.TotalPages.Should().Be(2);
        result.Value.HasNextPage.Should().BeTrue();
    }
}
