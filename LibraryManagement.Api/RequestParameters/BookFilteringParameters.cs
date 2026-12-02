using LibraryManagement.Api.Entities;
using Microsoft.AspNetCore.Mvc;

namespace LibraryManagement.Api.RequestParameters;

public record BookFilteringParameters([property: FromQuery(Name = "title")]string? Title, [property: FromQuery(Name = "categoryId")] int? CategoryId, [property:FromQuery(Name = "authorId")] int? AuthorId);
public record LoanFilteringParameters([property: FromQuery(Name = "loanStatus")] loanStatus? LoanStatus, [property: FromQuery(Name = "bookId")] int? BookId, [property: FromQuery(Name = "memberId")] int? MemberId);
