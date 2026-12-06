using ErrorOr;
using LibraryManagement.Api.DTOs.Authors;
using LibraryManagement.Api.Entities;
using LibraryManagement.Api.Filters;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SystemTextJsonPatch;

namespace LibraryManagement.Api.Controllers;

[Authorize(Roles = Roles.Librarian)]
[ServiceFilter(typeof(LogActionFilter))]
[ApiController]
[Route("api/[controller]")]
public class AuthorsController : WebApiController
{
    private readonly IAuthorsService _authorsService;

    public AuthorsController(IAuthorsService authorsService)
    {
        _authorsService = authorsService;
    }

    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(List<ReadAuthorDetailDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ReadAuthorDetailDto>>> GetAll([FromQuery] PaginationParameters pagination)
    {
        var result = await _authorsService.GetAllAsync(pagination);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }

    [AllowAnonymous]
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ReadAuthorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReadAuthorDto>> GetById(int id)
    {
        var result = await _authorsService.GetByIdAsync(id);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReadAuthorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ReadAuthorDto>> Create(CreateAuthorDto createAuthorDto)
    {
        var result = await _authorsService.CreateAsync(createAuthorDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPatch("{id:int}")]
    [Consumes("application/json-patch+json")]
    [ProducesResponseType(typeof(ReadAuthorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReadAuthorDto>> Patch(int id, JsonPatchDocument<PatchAuthorDto> patchDocument)
    {
        
        if (!IsPatchDocumentValid(patchDocument))
        {
            return ValidationProblem(ModelState);
        }
        var result = await _authorsService.PatchAsync(id, patchDocument);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ReadAuthorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReadAuthorDto>> Update(int id, UpdateAuthorDto updateAuthorDto)
    {
        var result = await _authorsService.UpdateAsync(id, updateAuthorDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(int id)
    {
        var result = await _authorsService.DeleteAsync(id);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return NoContent();
    }

    private bool IsPatchDocumentValid(JsonPatchDocument<PatchAuthorDto> patchDocument)
    {
        var patchDto = new PatchAuthorDto();
        patchDocument.ApplyTo(patchDto, jsonPatchError => ModelState.AddModelError(jsonPatchError.AffectedObject.GetType().Name, jsonPatchError.ErrorMessage));
        return TryValidateModel(patchDto);
    }
}
