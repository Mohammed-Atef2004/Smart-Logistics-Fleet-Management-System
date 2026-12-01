using API.Errors;
using Application.Features.Invoices.Commands.AddItem;
using Application.Features.Invoices.Commands.Cancel;
using Application.Features.Invoices.Commands.Create;
using Application.Features.Invoices.Commands.Issue;
using Application.Features.Invoices.Queries.GetAll;
using Application.Features.Invoices.Queries.GetById;
using Domain.Invoices;
using Domain.Invoices.ValueObjects;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InvoiceController : ControllerBase
    {
        private readonly IMediator _mediator;

        public InvoiceController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        {
            var query = new GetAllInvoicesQuery();

            var result = await _mediator.Send(query, cancellationToken);

            return Ok(result);
        }

        [HttpGet("{invoiceId:guid}")]
        public async Task<IActionResult> GetById(
            [FromRoute] Guid invoiceId,
            CancellationToken cancellationToken)
        {
            // Bind the route value explicitly; InvoiceId has no string
            // constructor convention MVC can use, so an unannotated parameter
            // was treated as a body and produced 415 for a plain GET.
            var query = new GetInvoiceByIdQuery(InvoiceId.From(invoiceId));

            var result = await _mediator.Send(query, cancellationToken);

            if (result == null)
                return this.ToProblemResult(InvoiceErrors.NotFound);

            return Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            CancellationToken cancellationToken)
        {
            var command = new CreateInvoiceCommand();

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return this.ToProblemResult(result.Error);

            return CreatedAtAction(
                nameof(GetById),
                new { invoiceId = result.Value.Id },
                result.Value);
        }

        [HttpPost("{invoiceId:guid}/add-item")]
        public async Task<IActionResult> AddItem(
            [FromRoute] Guid invoiceId,
            [FromBody] AddInvoiceItemRequest request,
            CancellationToken cancellationToken)
        {
            var command = new AddInvoiceItemCommand(
                InvoiceId.From(invoiceId),
                request.Description,
                request.Price,
                request.Quantity);

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return this.ToProblemResult(result.Error);

            return Ok(result);
        }

        [HttpPost("{invoiceId:guid}/issue")]
        public async Task<IActionResult> Issue(
            [FromRoute] Guid invoiceId,
            CancellationToken cancellationToken)
        {
            var command = new IssueInvoiceCommand(InvoiceId.From(invoiceId));

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return this.ToProblemResult(result.Error);

            return Ok(result);
        }

        [HttpPost("{invoiceId:guid}/cancel")]
        public async Task<IActionResult> Cancel(
            [FromRoute] Guid invoiceId,
            CancellationToken cancellationToken)
        {
            var command = new CancelInvoiceCommand(InvoiceId.From(invoiceId));

            var result = await _mediator.Send(command, cancellationToken);

            if (result.IsFailure)
                return this.ToProblemResult(result.Error);

            return Ok(result);
        }
    }


    public sealed class AddInvoiceItemRequest
    {
        public string Description { get; set; } = default!;

        public decimal Price { get; set; }

        public int Quantity { get; set; }
    }
}