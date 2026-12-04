namespace Domain.SharedKernel;

/// <summary>
/// One page of results together with the metadata a client needs to render
/// paging controls. List queries return this instead of a bare collection so
/// callers never have to guess whether the list was truncated.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int PageNumber,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;

    public bool HasPreviousPage => PageNumber > 1;

    public bool HasNextPage => PageNumber < TotalPages;

    public static PagedResult<T> Empty(int pageNumber, int pageSize)
        => new([], pageNumber, pageSize, 0);
}
