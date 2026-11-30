namespace API.Exceptions;

/// <summary>
/// One exception-to-HTTP mapping. Adding support for a new exception type is a
/// matter of implementing this interface and registering it in DI; the global
/// handler never needs to change.
/// </summary>
public interface IExceptionMapping
{
    /// <summary>Returns <c>true</c> when this mapping owns the exception.</summary>
    bool CanHandle(Exception exception);

    /// <summary>Describes the response and log severity for the exception.</summary>
    ExceptionMappingResult Map(Exception exception);
}
