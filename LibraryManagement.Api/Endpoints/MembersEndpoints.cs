using FluentValidation;
using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Loans;
using LibraryManagement.Api.DTOs.Members;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Errors;
using LibraryManagement.Api.Filters;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.RequestParameters;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace LibraryManagement.Api.Endpoints;

public static class MembersEndpoints
{
    public static void MapMemberEndPoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/members").WithTags("Members");
        group.MapGet("/", GetAll).Produces<List<ReadMemberDto>>(StatusCodes.Status200OK).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).RequireAuthorization(Roles.Librarian);
        group.MapGet("/{id:int}", GetById).WithName("GetMemberById").Produces<ReadMemberDto>(StatusCodes.Status200OK).Produces(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).RequireAuthorization(Roles.Librarian);
        group.MapGet("/{id:int}/loans", GetLoans).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).RequireAuthorization();
        group.MapPut("/{id:int}", Update).AddEndpointFilter<ValidationFilter<UpdateMemberDto>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).RequireAuthorization(Roles.Librarian);
        group.MapDelete("/{id:int}", Delete).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict).RequireAuthorization(Roles.Librarian);
        group.MapPatch("/{id:int}", Restore).ProducesProblem(StatusCodes.Status401Unauthorized).ProducesProblem(StatusCodes.Status403Forbidden).ProducesProblem(StatusCodes.Status404NotFound).RequireAuthorization(Roles.Librarian);
    }

    private static async Task<Ok<List<ReadMemberDto>>> GetAll(LibraryDbContext dbContext, MemberMapper mapper,
 int pageNumber = PaginationParameters.DefaultPageNumber, int pageSize = PaginationParameters.DefaultPageSize)
    {
        var paginationParameters = new PaginationParameters { PageNumber = pageNumber, PageSize = pageSize };
        var members = await dbContext.Members
     .OrderBy(m => m.Id)
            .Skip(paginationParameters.PageSize * (paginationParameters.PageNumber - 1))
     .Take(paginationParameters.PageSize)
            .ToListAsync();

        var readDtos = members.Select(mapper.ToReadDto).ToList();
        return TypedResults.Ok(readDtos);
    }

    private static async Task<Results<Ok<ReadMemberDto>, ProblemHttpResult>> GetById(int id, LibraryDbContext dbContext, MemberMapper mapper)
    {
        var member = await dbContext.Members.FindAsync(id);
        if (member == null)
            return MemberErrors.MemberNotFound(id);

        var readDto = mapper.ToReadDto(member);
        return TypedResults.Ok(readDto);
    }

    private static async Task<Results<Ok<List<ReadLoanDto>>, ProblemHttpResult>> GetLoans(int id, LibraryDbContext dbContext, LoanMapper mapper, ClaimsPrincipal claimsPrincipal)
    {
        var member = await dbContext.Members.FindAsync(id);
        if (member == null)
            return MemberErrors.MemberNotFound(id);

        var currentUserId = claimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier);
        var isLibrarian = claimsPrincipal.IsInRole(Roles.Librarian);

        if (!isLibrarian && member.UserId != currentUserId)
            return MemberErrors.Forbidden();

        var loans = await dbContext.Loans.Include(l => l.Book).Include(l => l.Member).Where(l => l.MemberId == id).OrderByDescending(l => l.LoanDate).ThenByDescending(l => l.Id).ToListAsync();
        var loanDtos = loans.Select(l => mapper.ToReadDto(l)).ToList();
        return TypedResults.Ok(loanDtos);
    }

    private static async Task<Results<Ok<ReadMemberDto>, ProblemHttpResult>> Update(int id, UpdateMemberDto memberDto, LibraryDbContext dbContext, MemberMapper mapper)
    {
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return MemberErrors.MemberNotFound(id);

        mapper.UpdateEntity(memberDto, existingMember);
        await dbContext.SaveChangesAsync();

        var readDto = mapper.ToReadDto(existingMember);
        return TypedResults.Ok(readDto);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(int id, LibraryDbContext dbContext)
    {
        var hasActiveLoans = await dbContext.Loans.AnyAsync(l => l.MemberId == id && l.ReturnDate == null);
        if (hasActiveLoans)
            return MemberErrors.HasActiveLoans(id);
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return MemberErrors.MemberNotFound(id);
        existingMember.IsActive = false;
        await dbContext.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Restore(int id, LibraryDbContext dbContext)
    {
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return MemberErrors.MemberNotFound(id);
        existingMember.IsActive = true;
        await dbContext.SaveChangesAsync();
        return TypedResults.NoContent();
    }
}
