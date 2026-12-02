using ErrorOr;
using LibraryManagement.Api.CustomResults;
using LibraryManagement.Api.DTOs.Authors;
using LibraryManagement.Api.RequestParameters;
using SystemTextJsonPatch;

namespace LibraryManagement.Api.Services.Contracts;

public interface IAuthorsService
{
    Task<ErrorOr<PagedResult<ReadAuthorDetailDto>>> GetAllAsync(PaginationParameters pagination);
    Task<ErrorOr<ReadAuthorDto>> GetByIdAsync(int id);
    Task<ErrorOr<ReadAuthorDto>> CreateAsync(CreateAuthorDto createDto);
    Task<ErrorOr<ReadAuthorDto>> UpdateAsync(int id, UpdateAuthorDto updateDto);
    Task<ErrorOr<Deleted>> DeleteAsync(int id);
    Task<ErrorOr<ReadAuthorDto>> PatchAsync(int id, JsonPatchDocument<PatchAuthorDto> patchDocument);
}
