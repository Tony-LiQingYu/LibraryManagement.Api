using LibraryManagement.Api.CustomResults;

namespace LibraryManagement.Api.Extensions;

public static class HttpResponseExtensions
{
    public static void AddPaginationHeaders<T>(this HttpResponse response, PagedResult<T> pagedResult)
    {
        AddPaginationHeaders(response, pagedResult.TotalCount, pagedResult.TotalPages);
    }

    public static void AddPaginationHeaders(this HttpResponse response, int totalCount, int totalPages)
    {
        response.Headers.Append("X-Total-Count", totalCount.ToString());
        response.Headers.Append("X-Total-Pages", totalPages.ToString());
    }
}
