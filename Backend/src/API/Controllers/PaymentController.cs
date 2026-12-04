using Application.Features.Payments;
using Application.Features.Payments.Queries;
using Application.Payments.Commands.ProcessPayment;
using Application.Payments.Commands.RefundPayment;
using Domain.SharedKernel;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/payments")]
public sealed class PaymentsController : ApiController
{
    public PaymentsController(ISender sender) : base(sender)
    {
    }

    // =========================================================
    // PROCESS PAYMENT
    // =========================================================
    [HttpPost("process")]
    public async Task<IActionResult> ProcessPayment(
        [FromBody] ProcessPaymentCommand command,
        CancellationToken ct)
    {
        var result = await _sender.Send(command, ct);

        if (result.IsFailure)
            return HandleFailure(result);

        return Created($"/api/payments/{result.Value}", new { id = result.Value });
    }

    // =========================================================
    // REFUND PAYMENT
    // =========================================================
    [HttpPut("{id:guid}/refund")]
    public async Task<IActionResult> RefundPayment(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new RefundPaymentCommand(id), ct);
        return result.IsSuccess ? NoContent() : HandleFailure(result);
    }

    // =========================================================
    // GET PAYMENT DETAILS
    // =========================================================
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PaymentDetailsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentDetails(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetPaymentDetailsQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : HandleFailure(result);
    }

    // =========================================================
    // PAYMENT HISTORY
    // =========================================================
    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<PaymentListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPaymentHistory(
        [FromQuery] Guid? invoiceId,
        [FromQuery] string? status,
        CancellationToken ct,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _sender.Send(
            new GetPaymentHistoryQuery(invoiceId, status, pageNumber, pageSize), ct);

        return result.IsSuccess ? Ok(result.Value) : HandleFailure(result);
    }
}
