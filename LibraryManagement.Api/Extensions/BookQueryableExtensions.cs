using LibraryManagement.Api.Entities;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.RequestParameters.Enums;

namespace LibraryManagement.Api.Extensions;

public static class BookQueryableExtensions
{
    public static IQueryable<Book> ApplyFiltering(this IQueryable<Book> query, BookFilteringParameters filteringParameters)
    {
        if (filteringParameters.Title is not null)
        {
            query = query.Where(b => b.Title.Contains(filteringParameters.Title));
        }

        if (filteringParameters.CategoryId is not null)
        {
            query = query.Where(b => b.CategoryId == filteringParameters.CategoryId);
        }

        if (filteringParameters.AuthorId is not null)
        {
            query = query.Where(b => b.Authors.Any(a => a.Id == filteringParameters.AuthorId));
        }
        return query;
    }

    public static IOrderedQueryable<Book> ApplySorting(this IQueryable<Book> query, SortingParameters<BookSortBy> sortingParameters)
    {
        IOrderedQueryable<Book> orderedQuery = sortingParameters.SortBy switch
        {
            BookSortBy.Title => sortingParameters.SortDirection == SortDirection.Ascending
                ? query.OrderBy(b => b.Title)
                : query.OrderByDescending(b => b.Title),
            BookSortBy.AvailableCopies => sortingParameters.SortDirection == SortDirection.Ascending
            ? query.OrderBy(b => b.AvailableCopies)
            : query.OrderByDescending(b => b.AvailableCopies),
            _ => query.OrderBy(b => b.Id)
        };
        orderedQuery = orderedQuery.ThenBy(b => b.Id);
        return orderedQuery;
    }
}
