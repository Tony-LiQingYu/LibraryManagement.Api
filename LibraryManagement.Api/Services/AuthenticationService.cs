using ErrorOr;
using LibraryManagement.Api.Common;
using LibraryManagement.Api.DataAccess;
using LibraryManagement.Api.DTOs.Members;
using LibraryManagement.Api.DTOs.Users;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Errors;
using LibraryManagement.Api.Mapping;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace LibraryManagement.Api.Services;

public class AuthenticationService : IAuthenticationService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly LibraryDbContext _dbContext;
    private readonly MemberMapper _memberMapper;
    private readonly IOptions<JwtSettings> _jwtSettings;

    public AuthenticationService(UserManager<ApplicationUser> userManager, LibraryDbContext dbContext, MemberMapper memberMapper, IOptions<JwtSettings> jwtSettings)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _memberMapper = memberMapper;
        _jwtSettings = jwtSettings;
    }

    public async Task<ErrorOr<string>> LoginAsync(LoginDto loginDto)
    {
        var user = await _userManager.FindByEmailAsync(loginDto.Email);
        if (user is null)
        {
            return AuthenticationErrors.InvalidCredentials();
        }

        var passwordVerificationResult = await _userManager.CheckPasswordAsync(user, loginDto.Password);
        if (!passwordVerificationResult)
        {
            return AuthenticationErrors.InvalidCredentials();
        }
        var roles = await _userManager.GetRolesAsync(user);
        var role = roles.First();

        return GenerateToken(user, role);
    }

    public async Task<ErrorOr<Created>> RegisterLibrarianAsync(RegisterLibrarianUserDto registerLibrarianUserDto)
    {
        var user = new ApplicationUser
        {
            UserName = registerLibrarianUserDto.Email,
            Email = registerLibrarianUserDto.Email
        };
        var result = await _userManager.CreateAsync(user, registerLibrarianUserDto.Password);
        if (!result.Succeeded)
        {
            return AuthenticationErrors.RegistrationFailed(result.Errors.First().Description);
        }
        await _userManager.AddToRoleAsync(user, Roles.Librarian);
        return Result.Created;
    }

    public async Task<ErrorOr<ReadMemberDto>> RegisterMemberAsync(RegisterMemberUserDto registerMemberUserDto)
    {
        using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var user = new ApplicationUser
        {
            UserName = registerMemberUserDto.Email,
            Email = registerMemberUserDto.Email
        };
        var result = await _userManager.CreateAsync(user, registerMemberUserDto.Password);
        if (!result.Succeeded)
        {
            return AuthenticationErrors.RegistrationFailed(result.Errors.First().Description);
        }
        await _userManager.AddToRoleAsync(user, Roles.Member);
        var Member = new Member
        {
            FirstName = registerMemberUserDto.FirstName,
            LastName = registerMemberUserDto.LastName,
            IsActive = true,
            UserId = user.Id
        };
        _dbContext.Members.Add(Member);
        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        return _memberMapper.ToReadDto(Member);
    }

    private string GenerateToken(ApplicationUser user, string role)
    {
       var claims = new List<Claim>
       {
           new Claim(JwtRegisteredClaimNames.Sub, user.Id),
           new Claim(JwtRegisteredClaimNames.Email, user.Email!),
           new Claim(ClaimTypes.Role, role)
       };
       var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Value.Key));
       var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
       var token = new JwtSecurityToken(
           issuer: _jwtSettings.Value.Issuer,
           audience: _jwtSettings.Value.Audience,
           claims: claims,
           expires: DateTime.Now.AddMinutes(_jwtSettings.Value.ExpirationInMinutes),
           signingCredentials: creds
       );
       return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
