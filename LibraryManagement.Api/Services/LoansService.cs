using ErrorOr;
using LibraryManagement.Api.CustomResults;
using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Books;
using LibraryManagement.Api.DTOs.Loans;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Errors;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.RequestParameters.Enums;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Services;

public class LoansService: ILoansService
{
    private readonly LibraryDbContext _dbContext;
    private readonly LoanMapper _loanMapper;
    public LoansService(LibraryDbContext dbContext, LoanMapper loanMapper)
    {
        _dbContext = dbContext;
        _loanMapper = loanMapper;
    }

    public async Task<ErrorOr<PagedResult<ReadLoanDto>>> GetAllAsync(PaginationParameters pagination,
       LoanFilteringParameters filteringParameters,
       SortingParameters<LoanSortBy> sortingParameters)
    {
        var query = _dbContext.Loans.Include(l => l.Member).Include(l => l.Book).AsQueryable();
        if (filteringParameters.BookId is not null)
        {
            query = query.Where(l => l.BookId == filteringParameters.BookId);
        }

        if (filteringParameters.MemberId is not null)
        {
            query = query.Where(l => l.MemberId == filteringParameters.MemberId);
        }

        if (filteringParameters.LoanStatus is not null)
        {
            query = filteringParameters.LoanStatus switch
            {
                loanStatus.Active => query.Where(l => l.ReturnDate == null && l.DueDate >= DateOnly.FromDateTime(DateTime.Today)),
                loanStatus.Overdue => query.Where(l => l.ReturnDate == null && l.DueDate < DateOnly.FromDateTime(DateTime.Today)),
                loanStatus.Returned => query.Where(l => l.ReturnDate != null)
            };
        }

        query = sortingParameters.SortBy switch
        {
            LoanSortBy.DueDate => sortingParameters.SortDirection == SortDirection.Ascending
                ? query.OrderBy(l => l.DueDate)
                : query.OrderByDescending(l => l.DueDate),
            LoanSortBy.LoanDate => sortingParameters.SortDirection == SortDirection.Ascending
                ? query.OrderBy(l => l.LoanDate)
                : query.OrderByDescending(l => l.LoanDate),
            _ => query.OrderBy(b => b.Id)
        };
        var totalCount = await query.CountAsync();

        var loans = await query.Skip(pagination.PageSize * (pagination.PageNumber - 1)).Take(pagination.PageSize).ToListAsync();
        var readDtos = loans.Select(_loanMapper.ToReadDto).ToList();

        return new PagedResult<ReadLoanDto>(readDtos, totalCount, pagination);
    }
    public async Task<ErrorOr<ReadLoanDto>> GetByIdAsync(int id)
    {
        var loan = await _dbContext.Loans.Include(l => l.Member).Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == id);
        if (loan == null)
        {
            return LoanErrors.NotFound(id);
        }
        return _loanMapper.ToReadDto(loan);
    }
    public async Task<ErrorOr<ReadLoanDto>> CreateAsync(CreateLoanDto createDto)
    {
        if (createDto.DueDate < createDto.LoanDate)
        {
            return LoanErrors.LoanDateAfterDueDate();
        }
        var book = await _dbContext.Books.FirstOrDefaultAsync(b => b.Id == createDto.BookId);
        if (book is null)
        {
            return LoanErrors.BookNotFound(createDto.BookId);
        }

        if (book.AvailableCopies == 0)
        {
            return LoanErrors.NoAvailableCopies(createDto.BookId);
        }   
        var member = await _dbContext.Members.FirstOrDefaultAsync(m => m.Id == createDto.MemberId);
        if (member is null)
        {
            return LoanErrors.MemberNotFound(createDto.MemberId);
        }

        if (!member.IsActive)
        {
            return LoanErrors.MemberInactive(createDto.MemberId);
        }

        var loan = _loanMapper.ToEntity(createDto);
        book.AvailableCopies--;
        loan.Book = book;
        loan.Member = member;
        _dbContext.Loans.Add(loan);
        await _dbContext.SaveChangesAsync();

        return _loanMapper.ToReadDto(loan);
    }

    public async Task<ErrorOr<ReadLoanDto>> ReturnAsync(int id)
    {
        var loan = await _dbContext.Loans.Include(l => l.Book).Include(l => l.Member).FirstOrDefaultAsync(l => l.Id == id);
        if (loan == null)
        {
            return LoanErrors.NotFound(id);
        }
        if (loan.ReturnDate is not null)
        {
            return LoanErrors.AlreadyReturned(id);
        }

        loan.ReturnDate = DateOnly.FromDateTime(DateTime.Today);
        loan.Book!.AvailableCopies++;
        _dbContext.Loans.Update(loan);
        await _dbContext.SaveChangesAsync();

        return _loanMapper.ToReadDto(loan);
    }
}
