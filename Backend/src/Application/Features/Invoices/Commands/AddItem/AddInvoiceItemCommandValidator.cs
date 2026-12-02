using Domain.Invoices;

namespace Application.Features.Invoices.Commands.AddItem
{
    public sealed class AddInvoiceItemCommandValidator : AbstractValidator<AddInvoiceItemCommand>
    {
        public AddInvoiceItemCommandValidator()
        {
            RuleFor(x => x.InvoiceId)
                .NotNull().WithMessage("Invoice id is required.");

            RuleFor(x => x.Description)
                .NotEmpty().WithMessage("Description is required.")
                .MaximumLength(InvoiceItem.MaxDescriptionLength)
                .WithMessage($"Description cannot exceed {InvoiceItem.MaxDescriptionLength} characters.");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Price must be greater than zero.");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
        }
    }
}
