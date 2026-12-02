namespace LibraryManagement.Api.Entities;

public class Loan
{
    public int Id { get; set; }
    public required int BookId { get; set; }
    public required int MemberId { get; set; }
    public Book? Book { get; set; }
    public required DateOnly DueDate { get; set; }
    public required DateOnly LoanDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public Member? Member { get; set; }
    public loanStatus Status => ReturnDate.HasValue ? loanStatus.Returned : (DueDate < DateOnly.FromDateTime(DateTime.Now) ? loanStatus.Overdue : loanStatus.Active);
}

public enum loanStatus
{
    Active,
    Returned,
    Overdue
}