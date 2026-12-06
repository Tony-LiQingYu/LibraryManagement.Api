using ErrorOr;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LibraryManagement.Api.Errors;

public static class AuthorErrors
{
    public static Error NotFound(int id) => Error.NotFound(
        description: $"An author with id {id} has not been found."
    );

    public static Error HasAssociatedBooks(int id) => Error.Conflict(
        description: $"Cannot delete author with id {id}, because they have associated books. Please remove or reassign the books first."
    );
}


public static class MemberErrors
{
    public static ProblemHttpResult MemberNotFound(int id) => TypedResults.Problem(
        detail: $"A member with id {id} has not been found.",
        statusCode: StatusCodes.Status404NotFound
    );

    public static ProblemHttpResult HasActiveLoans(int id) => TypedResults.Problem(
       detail: $"A member with id {id} has active loans and cannot be deleted.",
       statusCode: StatusCodes.Status409Conflict
   );

    public static ProblemHttpResult Forbidden() => TypedResults.Problem(
        detail: "The current user is not allowed to access this resource.",
        statusCode: StatusCodes.Status403Forbidden
    );
}

public static class AuthenticationErrors
{
    public static Error RegistrationFailed(string description) => Error.Validation(description: description);
    public static Error InvalidCredentials() => Error.Unauthorized(description: "Invalid email or password.");
}