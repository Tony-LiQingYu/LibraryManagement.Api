using LibraryManagement.Api.DTOs.Members;
using LibraryManagement.Api.DTOs.Users;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController:WebApiController
{
    private readonly IAuthenticationService _authenticationService;
    public AuthenticationController(IAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [HttpPost("register")]
    [ProducesResponseType(typeof(ReadMemberDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReadMemberDto>> Register(RegisterMemberUserDto registerMemberUserDto)
    {
        var result = await _authenticationService.RegisterMemberAsync(registerMemberUserDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }

        return Created();
    }

    [Authorize(Roles = Roles.Librarian)]
    [HttpPost("register-librarian")]
    [ProducesResponseType(typeof(ReadMemberDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult> RegisterLibrarian(RegisterLibrarianUserDto registerLibrarianUserDto)
    {
        var result = await _authenticationService.RegisterLibrarianAsync(registerLibrarianUserDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }

        return StatusCode(StatusCodes.Status201Created);
    }

    [HttpPost("login")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<string>> Login(LoginDto loginDto)
    {
        var result = await _authenticationService.LoginAsync(loginDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }
}
