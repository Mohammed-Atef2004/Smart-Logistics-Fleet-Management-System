using Domain.SharedKernel;
using FluentAssertions;

namespace Domain.Tests.SharedKernel;

public class PagedResultTests
{
    [Fact]
    public void Computes_total_pages_and_navigation_flags()
    {
        var page = new PagedResult<int>([1, 2], PageNumber: 2, PageSize: 2, TotalCount: 5);

        page.TotalPages.Should().Be(3);
        page.HasPreviousPage.Should().BeTrue();
        page.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public void Last_page_has_no_next_page()
    {
        var page = new PagedResult<int>([5], PageNumber: 3, PageSize: 2, TotalCount: 5);

        page.HasNextPage.Should().BeFalse();
        page.HasPreviousPage.Should().BeTrue();
    }

    [Fact]
    public void Empty_result_has_no_pages()
    {
        var page = PagedResult<int>.Empty(pageNumber: 1, pageSize: 20);

        page.TotalPages.Should().Be(0);
        page.HasNextPage.Should().BeFalse();
        page.HasPreviousPage.Should().BeFalse();
    }
}

public class PaginationRequestTests
{
    [Theory]
    [InlineData(0, 0, 1, 20)]
    [InlineData(-5, -1, 1, 20)]
    [InlineData(2, 10, 2, 10)]
    [InlineData(1, 500, 1, PaginationRequest.MaxPageSize)]
    public void Normalizes_out_of_range_values(int inputPage, int inputSize, int expectedPage, int expectedSize)
    {
        var page = PaginationRequest.Create(inputPage, inputSize);

        page.PageNumber.Should().Be(expectedPage);
        page.PageSize.Should().Be(expectedSize);
    }

    [Fact]
    public void Skip_is_offset_of_the_current_page()
    {
        var page = PaginationRequest.Create(pageNumber: 3, pageSize: 10);

        page.Skip.Should().Be(20);
    }
}
