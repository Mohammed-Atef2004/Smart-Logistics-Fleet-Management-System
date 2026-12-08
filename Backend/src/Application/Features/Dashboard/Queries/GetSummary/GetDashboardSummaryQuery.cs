namespace Application.Features.Dashboard.Queries.GetSummary;

/// <summary>
/// Read-only request for the control-tower dashboard. Every counter is
/// computed across the whole table, not just the first page of a list.
/// </summary>
public sealed record GetDashboardSummaryQuery
    : IRequest<Result<DashboardSummaryResponse>>;
