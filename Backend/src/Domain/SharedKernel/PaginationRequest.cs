namespace Domain.SharedKernel;

/// <summary>
/// Normalized paging input shared by every list query. The database bounds are
/// enforced in one place so a client cannot request an unbounded page
/// (<c>pageSize=1000000</c>) and exhaust the server.
/// </summary>
public readonly struct PaginationRequest
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int PageNumber { get; }

    public int PageSize { get; }

    public int Skip => (PageNumber - 1) * PageSize;

    private PaginationRequest(int pageNumber, int pageSize)
    {
        PageNumber = pageNumber;
        PageSize = pageSize;
    }

    public static PaginationRequest Create(int pageNumber, int pageSize)
    {
        var normalizedPage = pageNumber < 1 ? 1 : pageNumber;
        var normalizedSize = pageSize <= 0
            ? DefaultPageSize
            : Math.Min(pageSize, MaxPageSize);

        return new PaginationRequest(normalizedPage, normalizedSize);
    }
}
