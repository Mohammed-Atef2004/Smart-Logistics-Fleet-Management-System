using Domain.Inventory;
using Microsoft.EntityFrameworkCore;

namespace Application.Inventory.GetAllInventoryItems
{
    public sealed class GetAllInventoryItemsQueryHandler
        : IRequestHandler<GetAllInventoryItemsQuery, Result<PagedResult<GetAllInventoryItemsResponse>>>
    {
        private readonly IInventoryItemRepository _readRepository;

        public GetAllInventoryItemsQueryHandler(IInventoryItemRepository readRepository)
            => _readRepository = readRepository;

        public async Task<Result<PagedResult<GetAllInventoryItemsResponse>>> Handle(
            GetAllInventoryItemsQuery query,
            CancellationToken cancellationToken)
        {
            var page = PaginationRequest.Create(query.PageNumber, query.PageSize);

            var itemsQuery = _readRepository.EntityQuery;

            // activeOnly=true means "active items only". activeOnly=false used to
            // filter on IsActive == false, which returned only deactivated items;
            // it should return everything.
            if (query.ActiveOnly)
                itemsQuery = itemsQuery.Where(i => i.IsActive);

            itemsQuery = itemsQuery.OrderBy(i => i.ProductInfo.Name);

            var totalCount = await itemsQuery.CountAsync(cancellationToken);

            var items = await itemsQuery
                .Skip(page.Skip)
                .Take(page.PageSize)
                .ToListAsync(cancellationToken);

            var response = items
                .Select(item => new GetAllInventoryItemsResponse(
                    item.Id.Value,
                    item.ProductInfo.Sku,
                    item.ProductInfo.Name,
                    item.StockLevel.Quantity,
                    item.StockLevel.NeedsReorder,
                    item.StockLevel.IsOutOfStock,
                    item.IsActive))
                .ToList();

            return Result<PagedResult<GetAllInventoryItemsResponse>>.Success(
                new PagedResult<GetAllInventoryItemsResponse>(
                    response,
                    page.PageNumber,
                    page.PageSize,
                    totalCount));
        }
    }
}
