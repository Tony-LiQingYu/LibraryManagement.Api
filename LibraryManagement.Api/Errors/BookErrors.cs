using ErrorOr;

namespace LibraryManagement.Api.Errors;

public static class BookErrors
{
    public static Error NotFound(int id) => Error.NotFound(
        description: $"A book with id {id} has not been found."
    );

    public static Error CategoryNotFound(int id) => Error.Validation(
        description: $"Category with id {id} does not exist."
    );

    public static Error AuthorNotFound() => Error.Validation(
        description: "One or more of the provided author ids is not valid."
    );

    public static Error BookHasLoans(int id) => Error.Conflict(
        description: $"A book with id {id} has active loans and cannot be deleted."
    );

    public static Error NotEnoughAvailableCopies(int id) => Error.Conflict(
        description: $"A book with id {id} can not have TotalCopies reduced below the number of currently active loans."
    );
}

public static class LoanErrors
{
    public static Error NotFound(int id) => Error.NotFound(
        description: $"A loan with id {id} has not been found."
    );

    public static Error LoanDateAfterDueDate() => Error.Validation(
        description: "Due date must be after loan date."
    );

    public static Error BookNotFound(int id) => Error.Validation(
        description: $"A book with id {id} has not been found."
    );

    public static Error MemberNotFound(int id) => Error.Validation(
        description: $"A member with id {id} has not been found."
    );

    public static Error NoAvailableCopies(int bookId) => Error.Conflict(
        description: $"A book with id {bookId} has no available copies."
    );

    public static Error MemberInactive(int memberId) => Error.Conflict(
        description: $"A member with id {memberId} is inactive and cannot borrow books."
    );

    public static Error AlreadyReturned(int loanId) => Error.Conflict(
        description: $"A loan with id {loanId} has already been returned."
    );
}
