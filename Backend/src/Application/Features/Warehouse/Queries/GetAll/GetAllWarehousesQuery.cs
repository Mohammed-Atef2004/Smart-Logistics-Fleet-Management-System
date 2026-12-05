namespace Application.Warehouses.GetAllWarehouses
{
    public sealed record GetAllWarehousesQuery(
        bool ActiveOnly = true,
        int PageNumber = 1,
        int PageSize = 20)
        : IRequest<Result<PagedResult<GetAllWarehousesResponse>>>;
}
