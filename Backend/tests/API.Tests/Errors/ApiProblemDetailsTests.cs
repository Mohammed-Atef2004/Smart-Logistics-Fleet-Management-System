using API.Errors;
using API.Exceptions;
using Domain.SharedKernel;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace API.Tests.Errors;

/// <summary>
/// Unit tests for the shared Problem Details factory used by every controller.
/// </summary>
public class ApiProblemDetailsTests
{
    private static DefaultHttpContext CreateContext(string traceId = "trace-123")
    {
        var context = new DefaultHttpContext
        {
            TraceIdentifier = traceId,
        };
        context.Request.Path = "/api/test";
        return context;
    }

    [Fact]
    public void NotFound_error_maps_to_404_with_code_and_trace()
    {
        var context = CreateContext();
        var problem = ApiProblemDetails.Create(
            new Error("Vehicle.NotFound", "Vehicle was not found."),
            context);

        problem.Status.Should().Be(StatusCodes.Status404NotFound);
        problem.Type.Should().Be(ProblemTypes.NotFound);
        problem.Title.Should().Be(ProblemTypes.TitleFor(StatusCodes.Status404NotFound));
        problem.Detail.Should().Be("Vehicle was not found.");
        problem.Instance.Should().Be("/api/test");
        problem.Extensions["code"].Should().Be("Vehicle.NotFound");
        problem.Extensions["traceId"].Should().Be("trace-123");
    }

    [Fact]
    public void Conflict_error_maps_to_409()
    {
        var problem = ApiProblemDetails.Create(
            new Error("Shift.Overlap", "The driver already has a shift in this time window."),
            CreateContext());

        problem.Status.Should().Be(StatusCodes.Status409Conflict);
        problem.Type.Should().Be(ProblemTypes.Conflict);
    }

    [Fact]
    public void Invalid_credentials_map_to_401()
    {
        var problem = ApiProblemDetails.Create(
            new Error("User.InvalidCredentials", "Invalid email or password."),
            CreateContext());

        problem.Status.Should().Be(StatusCodes.Status401Unauthorized);
        problem.Type.Should().Be(ProblemTypes.Unauthorized);
    }

    [Fact]
    public void Internal_error_hides_the_domain_message()
    {
        const string sensitive = "Token generation failed because key=SuperSecret";
        var problem = ApiProblemDetails.Create(
            new Error("User.Security.TokenGenerationFailed", sensitive),
            CreateContext());

        problem.Status.Should().Be(StatusCodes.Status500InternalServerError);
        problem.Type.Should().Be(ProblemTypes.InternalServerError);
        problem.Detail.Should().NotContain("SuperSecret");
        problem.Detail.Should().NotContain("Token generation failed because");
    }

    [Fact]
    public void Validation_result_groups_failures_by_code()
    {
        var validationResult = ValidationResult.WithErrors(new[]
        {
            new Error("Email", "Email is invalid."),
            new Error("Email", "Email is required."),
            new Error("Password", "Password is required."),
        });

        var context = CreateContext();
        var problem = ApiProblemDetails.Create(validationResult, context);

        problem.Status.Should().Be(StatusCodes.Status400BadRequest);
        problem.Type.Should().Be(ProblemTypes.Validation);
        problem.Title.Should().Be("Validation failed");

        var errors = problem.Extensions["errors"]
            .Should().BeOfType<Dictionary<string, string[]>>().Subject;

        errors["Email"].Should().BeEquivalentTo(new[]
        {
            "Email is invalid.",
            "Email is required.",
        });
        errors["Password"].Should().ContainSingle("Password is required.");
    }

    [Fact]
    public void ToActionResult_sets_status_and_problem_content_type()
    {
        var result = ApiProblemDetails.ToActionResult(
            new Error("Vehicle.NotFound", "Vehicle was not found."),
            CreateContext());

        var objectResult = result.Should().BeOfType<ObjectResult>().Subject;
        objectResult.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        objectResult.ContentTypes.Should().Contain(ApiProblemDetails.ContentType);
        objectResult.Value.Should().BeOfType<ProblemDetails>();
    }

    [Fact]
    public void Converting_a_successful_result_to_an_error_throws()
    {
        Action act = () => ApiProblemDetails.Create(Result.Success(), CreateContext());

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(401, ProblemTypes.Unauthorized, "Auth.Unauthorized")]
    [InlineData(403, ProblemTypes.Forbidden, "Auth.Forbidden")]
    [InlineData(404, ProblemTypes.NotFound, "Http.NotFound")]
    [InlineData(405, ProblemTypes.MethodNotAllowed, "Http.MethodNotAllowed")]
    [InlineData(406, ProblemTypes.NotAcceptable, "Http.NotAcceptable")]
    [InlineData(415, ProblemTypes.UnsupportedMediaType, "Http.UnsupportedMediaType")]
    public void CreateForStatus_produces_the_shared_contract(
        int statusCode,
        string expectedType,
        string expectedCode)
    {
        var problem = ApiProblemDetails.CreateForStatus(statusCode, CreateContext());

        problem.Status.Should().Be(statusCode);
        problem.Type.Should().Be(expectedType);
        problem.Title.Should().Be(ProblemTypes.TitleFor(statusCode));
        problem.Detail.Should().NotBeNullOrWhiteSpace();
        problem.Extensions["code"].Should().Be(expectedCode);
        problem.Extensions["traceId"].Should().Be("trace-123");
    }
}
