using LibraryManagement.Api.Entities;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.RequestParameters.Enums;

namespace LibraryManagement.Api.Extensions;

public static class LoanQueryableExtensions
{
    public static IQueryable<Loan> ApplyFiltering(this IQueryable<Loan> query, LoanFilteringParameters filteringParameters)
    {
        if (filteringParameters.BookId is not null)
        {
            query = query.Where(b => b.BookId == filteringParameters.BookId);
        }

        if (filteringParameters.MemberId is not null)
        {
            query = query.Where(b => b.MemberId == filteringParameters.MemberId);
        }

        if (filteringParameters.LoanStatus is not null)
        {
            query = filteringParameters.LoanStatus switch
            {
                loanStatus.Returned => query.Where(l => l.ReturnDate != null),
                loanStatus.Overdue => query.Where(l => l.ReturnDate == null && l.DueDate < DateOnly.FromDateTime(DateTime.Today)),
                loanStatus.Active => query.Where(l => l.ReturnDate == null && l.DueDate >= DateOnly.FromDateTime(DateTime.Today)),
                _ => throw new ArgumentOutOfRangeException(nameof(filteringParameters.LoanStatus), filteringParameters.LoanStatus, "Unsupported loan status.")
            };
        }
        return query;
    }

    public static IOrderedQueryable<Loan> ApplySorting(this IQueryable<Loan> query, SortingParameters<LoanSortBy> sortingParameters)
    {
        IOrderedQueryable<Loan> orderedQuery = sortingParameters.SortBy switch
        {
            LoanSortBy.DueDate => sortingParameters.SortDirection == SortDirection.Ascending
                ? query.OrderBy(l => l.DueDate)
                : query.OrderByDescending(l => l.DueDate),
            LoanSortBy.LoanDate => sortingParameters.SortDirection == SortDirection.Ascending
                ? query.OrderBy(l => l.LoanDate)
                : query.OrderByDescending(l => l.LoanDate),
            _ => query.OrderBy(b => b.Id)
        };
        orderedQuery = orderedQuery.ThenBy(b => b.Id);
        return orderedQuery;
    }
}
