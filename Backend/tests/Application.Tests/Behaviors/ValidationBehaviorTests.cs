using Application.Common.Behaviors;
using FluentAssertions;
using FluentValidation;
using MediatR;

namespace Application.Tests.Behaviors;

/// <summary>
/// Pins the contract of the existing MediatR validation behavior: invalid
/// requests never reach the handler, and the failures surface as a single
/// <see cref="ValidationException"/> for the API layer to translate.
/// </summary>
public class ValidationBehaviorTests
{
    private sealed record TestRequest(string Value) : IRequest<string>;

    private sealed class FailingValidator : AbstractValidator<TestRequest>
    {
        public FailingValidator()
        {
            RuleFor(request => request.Value)
                .NotEmpty()
                .WithMessage("Value is required.");
        }
    }

    private sealed class PassingValidator : AbstractValidator<TestRequest>
    {
        public PassingValidator()
        {
            RuleFor(request => request.Value).NotEmpty();
        }
    }

    [Fact]
    public async Task Handle_throws_ValidationException_and_does_not_call_the_handler_when_validation_fails()
    {
        var behavior = new ValidationBehavior<TestRequest, string>(new[] { new FailingValidator() });
        var handlerCalled = false;

        Task<string> Next(CancellationToken _)
        {
            handlerCalled = true;
            return Task.FromResult("ok");
        }

        var act = () => behavior.Handle(new TestRequest(string.Empty), Next, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<ValidationException>();
        exception.Which.Errors.Should().ContainSingle(failure =>
            failure.PropertyName == nameof(TestRequest.Value) &&
            failure.ErrorMessage == "Value is required.");
        handlerCalled.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_calls_the_handler_when_validation_passes()
    {
        var behavior = new ValidationBehavior<TestRequest, string>(new[] { new PassingValidator() });
        var handlerCalled = false;

        Task<string> Next(CancellationToken _)
        {
            handlerCalled = true;
            return Task.FromResult("ok");
        }

        var result = await behavior.Handle(new TestRequest("value"), Next, CancellationToken.None);

        result.Should().Be("ok");
        handlerCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_calls_the_handler_when_no_validators_are_registered()
    {
        var behavior = new ValidationBehavior<TestRequest, string>(Array.Empty<IValidator<TestRequest>>());
        var handlerCalled = false;

        Task<string> Next(CancellationToken _)
        {
            handlerCalled = true;
            return Task.FromResult("ok");
        }

        var result = await behavior.Handle(new TestRequest(string.Empty), Next, CancellationToken.None);

        result.Should().Be("ok");
        handlerCalled.Should().BeTrue();
    }
}
