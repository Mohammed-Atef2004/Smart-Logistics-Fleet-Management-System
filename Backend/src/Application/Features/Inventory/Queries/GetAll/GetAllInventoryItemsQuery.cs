namespace Application.Inventory.GetAllInventoryItems
{
    // ────────────────────────── Query ──────────────────────────

    public sealed record GetAllInventoryItemsQuery(
        bool ActiveOnly = true,
        int PageNumber = 1,
        int PageSize = 20)
        : IRequest<Result<PagedResult<GetAllInventoryItemsResponse>>>;
}
