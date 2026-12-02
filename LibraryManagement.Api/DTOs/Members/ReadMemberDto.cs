namespace LibraryManagement.Api.DTOs.Members;

public record ReadMemberDto
{
    public int Id { get; init; }
    public required string FirstName { get; init; }
    public required string LastName { get; init; }
    public bool IsActive { get; init; }
}
