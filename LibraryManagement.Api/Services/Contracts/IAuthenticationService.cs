using ErrorOr;
using LibraryManagement.Api.DTOs.Members;
using LibraryManagement.Api.DTOs.Users;

namespace LibraryManagement.Api.Services.Contracts;

public interface IAuthenticationService
{
    Task<ErrorOr<ReadMemberDto>> RegisterMemberAsync(RegisterMemberUserDto registerMemberUserDto);
    Task<ErrorOr<string>> LoginAsync(LoginDto loginDto);
    Task<ErrorOr<Created>> RegisterLibrarianAsync(RegisterLibrarianUserDto registerLibrarianUserDto);
}
