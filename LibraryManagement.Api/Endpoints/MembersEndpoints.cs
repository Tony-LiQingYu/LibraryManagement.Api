using FluentValidation;
using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Loans;
using LibraryManagement.Api.DTOs.Members;
using LibraryManagement.Api.Filters;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.RequestParameters;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace LibraryManagement.Api.Endpoints;

public static class MembersEndpoints
{
    public static void MapMemberEndPoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/members").WithTags("Members");
        group.MapGet("/", GetAll).Produces<List<ReadMemberDto>>(StatusCodes.Status200OK);
        group.MapGet("/{id:int}", GetById).Produces<ReadMemberDto>(StatusCodes.Status200OK).Produces(StatusCodes.Status404NotFound).WithName("GetMemberById");
        group.MapPost("/", Create).AddEndpointFilter<ValidationFilter<CreateMemberDto>>().ProducesProblem(StatusCodes.Status400BadRequest);
        group.MapGet("/{id:int}/loans", GetLoans).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/{id:int}", Update).AddEndpointFilter<ValidationFilter<UpdateMemberDto>>().ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id:int}", Delete).ProducesProblem(StatusCodes.Status404NotFound).ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPatch("/{id:int}", Restore).ProducesProblem(StatusCodes.Status404NotFound);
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
            return TypedResults.Problem(
         detail: $"A member with Id {id} has not been found.",
                statusCode: StatusCodes.Status404NotFound
            );

        var readDto = mapper.ToReadDto(member);
        return TypedResults.Ok(readDto);
    }

    private static async Task<Results<Ok<List<ReadLoanDto>>, ProblemHttpResult>> GetLoans(int id, LibraryDbContext dbContext, LoanMapper mapper)
    {
        var member = await dbContext.Members.FindAsync(id);
        if (member == null)
            return TypedResults.Problem(
         detail: $"A member with Id {id} has not been found.",
                statusCode: StatusCodes.Status404NotFound
            );

        var loans = await dbContext.Loans.Include(l => l.Book).Include(l => l.Member).Where(l => l.MemberId == id).OrderByDescending(l => l.LoanDate).ToListAsync();
        var loanDtos = loans.Select(l => mapper.ToReadDto(l)).ToList();
        return TypedResults.Ok(loanDtos);
    }

    private static async Task<CreatedAtRoute<ReadMemberDto>> Create(CreateMemberDto memberDto, LibraryDbContext dbContext, MemberMapper mapper)
    {
        var member = mapper.ToEntity(memberDto);
        member.IsActive = true;
        dbContext.Members.Add(member);
        await dbContext.SaveChangesAsync();

        var readDto = mapper.ToReadDto(member);
        return TypedResults.CreatedAtRoute(readDto, "GetMemberById", new { id = member.Id });
    }

    private static async Task<Results<Ok<ReadMemberDto>, ProblemHttpResult>> Update(int id, UpdateMemberDto memberDto, LibraryDbContext dbContext, MemberMapper mapper)
    {
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return TypedResults.Problem(
         detail: $"A member with Id {id} cannot be found.",
         statusCode: StatusCodes.Status404NotFound
            );

        mapper.UpdateEntity(memberDto, existingMember);
        await dbContext.SaveChangesAsync();

        var readDto = mapper.ToReadDto(existingMember);
        return TypedResults.Ok(readDto);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Delete(int id, LibraryDbContext dbContext)
    {
        var hasActiveLoans = await dbContext.Loans.AnyAsync(l => l.MemberId == id && l.ReturnDate == null);
        if (hasActiveLoans)
            return TypedResults.Problem(
         detail: $"A member with Id {id} cannot be deactivated because they have active loans.",
         statusCode: StatusCodes.Status409Conflict
            );
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return TypedResults.Problem(
         detail: $"A member with Id {id} has not be found.",
         statusCode: StatusCodes.Status404NotFound
            );
        existingMember.IsActive = false;
        await dbContext.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> Restore(int id, LibraryDbContext dbContext)
    {
        var existingMember = await dbContext.Members.FindAsync(id);
        if (existingMember is null)
            return TypedResults.Problem(
         detail: $"A member with Id {id} has not be found.",
         statusCode: StatusCodes.Status404NotFound
            );
        existingMember.IsActive = true;
        await dbContext.SaveChangesAsync();
        return TypedResults.NoContent();
    }
}
