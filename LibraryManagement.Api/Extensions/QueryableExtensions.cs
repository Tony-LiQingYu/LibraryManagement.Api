using LibraryManagement.Api.CustomResults;
using LibraryManagement.Api.DTOs.Authors;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.RequestParameters;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Extensions;

public static class QueryableExtensions
{
    public static async Task<PagedResult<TReadDto>> ToPagedResultAsync<TEntity, TReadDto>(this IOrderedQueryable<TEntity> query, PaginationParameters pagination, Func<TEntity, TReadDto> mappingFunction)
    {
        var totalCount = await query.CountAsync();
        var authors = await query
            .Skip(pagination.PageSize * (pagination.PageNumber - 1))
            .Take(pagination.PageSize)
            .ToListAsync();

        var authorDtos = authors.Select(mappingFunction).ToList();
        return new PagedResult<TReadDto>(authorDtos, totalCount, pagination);
    }
}
