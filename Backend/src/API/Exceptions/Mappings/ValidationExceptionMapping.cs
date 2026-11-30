using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace API.Exceptions.Mappings;

/// <summary>
/// FluentValidation throws <see cref="ValidationException"/> from the MediatR
/// <c>ValidationBehavior</c>. A validation failure is a client error: return
/// 400 with every failure grouped by property name.
/// </summary>
public sealed class ValidationExceptionMapping : IExceptionMapping
{
    public bool CanHandle(Exception exception) => exception is ValidationException;

    public ExceptionMappingResult Map(Exception exception)
    {
        var validationException = (ValidationException)exception;

        var errors = validationException.Errors
            .Where(failure => failure is not null)
            .GroupBy(failure => string.IsNullOrWhiteSpace(failure.PropertyName)
                ? "Request"
                : failure.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(failure => failure.ErrorMessage)
                    .Where(message => !string.IsNullOrWhiteSpace(message))
                    .Distinct()
                    .ToArray());

        return new ExceptionMappingResult
        {
            StatusCode = StatusCodes.Status400BadRequest,
            Title = "Validation failed",
            Type = ProblemTypes.Validation,
            Detail = "One or more validation errors occurred.",
            Errors = errors,
            // Validation failures are expected traffic, not incidents.
            LogLevel = LogLevel.Information,
        };
    }
}
