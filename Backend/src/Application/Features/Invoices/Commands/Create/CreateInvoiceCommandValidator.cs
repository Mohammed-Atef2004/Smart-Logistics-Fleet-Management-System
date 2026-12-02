namespace Application.Features.Invoices.Commands.Create
{
    /// <summary>
    /// <see cref="CreateInvoiceCommand"/> carries no payload, so there is nothing
    /// to validate beyond the command being present.
    /// </summary>
    public sealed class CreateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
    {
        public CreateInvoiceCommandValidator()
        {
            RuleFor(x => x).NotNull().WithMessage("Command cannot be null.");
        }
    }
}
