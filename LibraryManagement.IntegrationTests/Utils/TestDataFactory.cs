using LibraryManagement.Api.DTOs.Authors;
using LibraryManagement.Api.DTOs.Books;
using System.Net.Http.Json;

namespace LibraryManagement.IntegrationTests.Utils;

public class TestDataFactory
{
    private readonly HttpClient _client;

    public TestDataFactory(HttpClient client)
    {
        _client = client;
    }

    public async Task<ReadAuthorDetailDto> CreateAuthorAsync(string firstName = "John", string lastName = "Doe", int yearOfBirth = 1980)
    {
        var createAuthorDto = new CreateAuthorDto { FirstName = firstName, LastName = lastName, YearOfBirth = yearOfBirth };

        var createAuthorResponse = await _client.PostAsJsonAsync("/api/authors", createAuthorDto);
        await createAuthorResponse.EnsureSuccessStatusCodeWithDetailsAsync();

        var createdAuthor = await createAuthorResponse.ReadPayloadAsync<ReadAuthorDetailDto>();

        return createdAuthor!;
    }

    public async Task<ReadBookDto> CreateBooksAsync(int[] authorIds, int categoryId, string title = "Some Title", int totalCopies = 3)
    {
        var createBookDto = new CreateBookDto
        {
            Title = title,
            TotalCopies = totalCopies,
            CategoryId = categoryId,
            AuthorIds = authorIds
        };
        var createBookResponse = await _client.PostAsJsonAsync("/api/books", createBookDto);
        await createBookResponse.EnsureSuccessStatusCodeWithDetailsAsync();

        var createBook = await createBookResponse.ReadPayloadAsync<ReadBookDto>();
        return createBook!;
    }

    public async Task<ReadBookDto> CreateBooksAsync(int categoryId, string title = "Some Title", int totalCopies = 3)
    {
        var author = await CreateAuthorAsync();
        return await CreateBooksAsync([author!.Id], categoryId, title, totalCopies);
    }
}
