using ErrorOr;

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
