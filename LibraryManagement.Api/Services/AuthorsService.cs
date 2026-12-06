using ErrorOr;
using LibraryManagement.Api.CustomResults;
using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Authors;
using LibraryManagement.Api.Errors;
using LibraryManagement.Api.Extensions;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.EntityFrameworkCore;
using SystemTextJsonPatch;

namespace LibraryManagement.Api.Services;

public class AuthorsService : IAuthorsService
{
    private readonly LibraryDbContext _dbContext;
    private readonly AuthorMapper _authorMapper;

    public AuthorsService(LibraryDbContext dbContext, AuthorMapper authorMapper)
    {
        _dbContext = dbContext;
        _authorMapper = authorMapper;
    }

    public async Task<ErrorOr<ReadAuthorDto>> PatchAsync(int id, JsonPatchDocument<PatchAuthorDto> patchDocument)
    {
        var author = await _dbContext.Authors.Include(a => a.Books.OrderBy(b => b.Id)).FirstOrDefaultAsync(a => a.Id == id);
        if (author == null)
        {
            return AuthorErrors.NotFound(id);
        }

        var patchDto = _authorMapper.ToPatchDto(author);
        patchDocument.ApplyTo(patchDto);
        _authorMapper.UpdateEntity(patchDto, author);
        await _dbContext.SaveChangesAsync();

        return _authorMapper.ToReadDto(author);
    }

    public async Task<ErrorOr<PagedResult<ReadAuthorDetailDto>>> GetAllAsync(PaginationParameters pagination)
    {
        var query = _dbContext.Authors.OrderBy(a => a.Id);

        return await query.ToPagedResultAsync(pagination, a => _authorMapper.ToReadDetailDto(a));
    }

    public async Task<ErrorOr<ReadAuthorDto>> GetByIdAsync(int id)
    {
 var author = await _dbContext.Authors.Include(a => a.Books.OrderBy(b => b.Id)).FirstOrDefaultAsync(a => a.Id == id);
        if (author == null)
        {
     return AuthorErrors.NotFound(id);
        }

        return _authorMapper.ToReadDto(author);
    }

    public async Task<ErrorOr<ReadAuthorDto>> CreateAsync(CreateAuthorDto createDto)
    {
        var author = _authorMapper.ToEntity(createDto);
        _dbContext.Authors.Add(author);
        await _dbContext.SaveChangesAsync();

 var authorDto = _authorMapper.ToReadDto(author);
        return authorDto;
    }

    public async Task<ErrorOr<ReadAuthorDto>> UpdateAsync(int id, UpdateAuthorDto updateDto)
    {
 var existingAuthor = await _dbContext.Authors.Include(a => a.Books.OrderBy(b => b.Id)).FirstOrDefaultAsync(a => a.Id == id);

        if (existingAuthor == null)
 {
     return AuthorErrors.NotFound(id);
        }

 _authorMapper.UpdateEntity(updateDto, existingAuthor);
        await _dbContext.SaveChangesAsync();

 return _authorMapper.ToReadDto(existingAuthor);
    }

    public async Task<ErrorOr<Deleted>> DeleteAsync(int id)
    {
        var author = await _dbContext.Authors.Include(a => a.Books).FirstOrDefaultAsync(a => a.Id == id);

        if (author == null)
 {
     return AuthorErrors.NotFound(id);
        }

 if (author.Books.Any())
        {
     return AuthorErrors.HasAssociatedBooks(id);
        }

        _dbContext.Authors.Remove(author);
        await _dbContext.SaveChangesAsync();

        return Result.Deleted;
    }
}
