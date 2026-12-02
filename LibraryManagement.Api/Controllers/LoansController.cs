using LibraryManagement.Api.DTOs.Books;
using LibraryManagement.Api.DTOs.Loans;
using LibraryManagement.Api.RequestParameters;
using LibraryManagement.Api.RequestParameters.Enums;
using LibraryManagement.Api.Services;
using LibraryManagement.Api.Services.Contracts;
using Microsoft.AspNetCore.Http.Headers;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoansController: WebApiController
{
    private readonly ILoansService _loansService;

    public LoansController(ILoansService loansService)
    {
        _loansService = loansService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ReadLoanDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ReadLoanDto>>> GetAll([FromQuery] PaginationParameters pagination, [FromQuery] LoanFilteringParameters filteringParameters, [FromQuery] SortingParameters<LoanSortBy> sortingParameters)
    {
        var result = await _loansService.GetAllAsync(pagination, filteringParameters, sortingParameters);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }

        Response.Headers.Append("X-Total-Count", result.Value.TotalCount.ToString());
        Response.Headers.Append("X-Total-Pages", result.Value.TotalPages.ToString());
        return Ok(result.Value.Items);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ReadLoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReadLoanDto>> GetById(int id)
    {
        var result = await _loansService.GetByIdAsync(id);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ReadLoanDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReadLoanDto>> Create(CreateLoanDto createDto)
    {
        var result = await _loansService.CreateAsync(createDto);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPatch("{id:int}/return")]
    [ProducesResponseType(typeof(ReadLoanDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReadLoanDto>> ReturnLoan(int id)
    {
        var result = await _loansService.ReturnAsync(id);
        if (result.IsError)
        {
            return Problem(result.FirstError);
        }
        return Ok(result.Value);
    }
}
