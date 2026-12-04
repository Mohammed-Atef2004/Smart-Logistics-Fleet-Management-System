using Application.Features.Claims.Commands.ApproveClaim;
using Application.Features.Claims.Commands.ProcessClaimPayment;
using Application.Features.Claims.Commands.RejectClaim;
using Application.Features.Claims.Commands.StartClaimReview;
using Application.Features.Claims.Commands.SubmitClaim;
using Application.Features.Claims.DTOs;
using Application.Features.Claims.Queries.GetClaimDetails;
using Application.Features.Claims.Queries.GetClaimsByStatus;
using Application.Features.Claims.Queries.GetPendingClaims;
using Domain.Claims.Enums;
using Domain.SharedKernel;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/claims")]
public sealed class ClaimsController : ApiController
{
    public ClaimsController(ISender sender) : base(sender)
    {
    }

    // =========================================================
    // SUBMIT CLAIM
    // =========================================================
    [HttpPost("submit")]
    public async Task<IActionResult> SubmitClaim(
        [FromBody] SubmitClaimCommand command,
        CancellationToken ct)
    {
        var result = await _sender.Send(command, ct);

        if (result.IsFailure)
            return HandleFailure(result);

        return Created($"/api/claims/{result.Value}", new { id = result.Value });
    }

    // =========================================================
    // START REVIEW
    // =========================================================
    [HttpPut("{id:guid}/start-review")]
    public async Task<IActionResult> StartReview(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new StartClaimReviewCommand(id), ct);
        return result.IsSuccess ? NoContent() : HandleFailure(result);
    }

    // =========================================================
    // APPROVE CLAIM
    // =========================================================
    [HttpPut("{id:guid}/approve")]
    public async Task<IActionResult> Approve(
        Guid id,
        [FromBody] ApproveClaimRequest request,
        CancellationToken ct)
    {
        var result = await _sender.Send(
            new ApproveClaimCommand(id, request.ApprovedAmount, request.Currency),
            ct);

        return result.IsSuccess ? NoContent() : HandleFailure(result);
    }

    // =========================================================
    // REJECT CLAIM
    // =========================================================
    [HttpPut("{id:guid}/reject")]
    public async Task<IActionResult> Reject(
        Guid id,
        [FromBody] RejectClaimRequest request,
        CancellationToken ct)
    {
        var result = await _sender.Send(
            new RejectClaimCommand(id, request.Reason),
            ct);

        return result.IsSuccess ? NoContent() : HandleFailure(result);
    }

    // =========================================================
    // PROCESS PAYMENT
    // =========================================================
    [HttpPut("{id:guid}/process-payment")]
    public async Task<IActionResult> ProcessPayment(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new ProcessClaimPaymentCommand(id), ct);
        return result.IsSuccess ? NoContent() : HandleFailure(result);
    }

    // =========================================================
    // GET CLAIM DETAILS
    // =========================================================
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ClaimDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _sender.Send(new GetClaimDetailsQuery(id), ct);
        return result.IsSuccess ? Ok(result.Value) : HandleFailure(result);
    }

    // =========================================================
    // GET PENDING CLAIMS
    // =========================================================
    [HttpGet("pending")]
    [ProducesResponseType(typeof(PagedResult<ClaimSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPending(
        CancellationToken ct,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _sender.Send(
            new GetPendingClaimsQuery(pageNumber, pageSize), ct);
        return result.IsSuccess ? Ok(result.Value) : HandleFailure(result);
    }

    // =========================================================
    // GET BY STATUS
    // =========================================================
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ClaimSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByStatus(
        [FromQuery] ClaimStatus status,
        CancellationToken ct,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _sender.Send(
            new GetClaimsByStatusQuery(status, pageNumber, pageSize), ct);
        return result.IsSuccess ? Ok(result.Value) : HandleFailure(result);
    }
}

// =========================================================
// Request DTOs
// =========================================================

public sealed record ApproveClaimRequest(
    decimal ApprovedAmount,
    string Currency);

public sealed record RejectClaimRequest(
    string Reason);
