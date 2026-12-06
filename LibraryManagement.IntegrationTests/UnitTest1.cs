using LibraryManagement.Api.DTOs.Books;
using LibraryManagement.Api.DTOs.Categories;
using LibraryManagement.Api.DTOs.Users;
using LibraryManagement.Api.Entities;
using LibraryManagement.IntegrationTests.Utils;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Json;

namespace LibraryManagement.IntegrationTests;

public abstract class IntegrationTestBase
{
    protected abstract string DatabaseName { get; }
    protected virtual string BaseUrl => string.Empty;
    protected WebApplicationFactory<Program> Factory;
    protected HttpClient Client;
    protected TestDataFactory _testDataFactory;
    private const string LibrarianEmail = "vraj@murraystate.edu";
    private const string LibrarianPassword = "Zhang76*";

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<Api.DataAccess.LibraryDbContext>>();
                services.RemoveAll<Api.DataAccess.LibraryDbContext>();
                services.AddDbContext<Api.DataAccess.LibraryDbContext>(options =>
                {
                    options.UseInMemoryDatabase(DatabaseName).ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning));
                });
                services.Configure<PasswordHasherOptions>(options =>
                {
                    options.IterationCount = 1; // Reduce the iteration count for faster hashing during tests
                });
            });
            builder.UseSetting("JwtSettings:Key", "integration-tests-signing-key-at-least-32-bytes-long");
        });
        Client = Factory.CreateClient();
        _testDataFactory = new TestDataFactory(Client);
    }
    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        Client.Dispose();
        Factory.Dispose();
    }
    [SetUp]
    public async Task SetUp()
    {
        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<Api.DataAccess.LibraryDbContext>();
        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();

        await CreateLibrarianAsync();
        var librarianToken = await LoginAsync(LibrarianEmail, LibrarianPassword);
        Client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", librarianToken);
    }

    protected async Task<HttpResponseMessage> GetWithQuery(string uri, Dictionary<string, string?> queryParams)
    {
        var url = QueryHelpers.AddQueryString(uri, queryParams);
        return await Client.GetAsync(url);
    }

    protected async Task<HttpResponseMessage> PostAsync<T>(T createDto)
    {
        return await Client.PostAsJsonAsync(BaseUrl, createDto);
    }

    protected async Task<HttpResponseMessage> GetByIdAsync(int id)
    {
        return await Client.GetAsync($"{BaseUrl}/{id}");
    }

    protected async Task<HttpResponseMessage> GetAllAsync()
    {
        return await Client.GetAsync($"{BaseUrl}");
    }

    protected async Task<HttpResponseMessage> PutAsync<T>(T updateDto, int id)
    {
        return await Client.PutAsJsonAsync($"{BaseUrl}/{id}", updateDto);
    }

    protected async Task<TReadDto> CreateAsync<TCreateDto, TReadDto>(TCreateDto createDto)
    {
        var response = await PostAsync(createDto);
        await response.EnsureSuccessStatusCodeWithDetailsAsync();
        return (await response.ReadPayloadAsync<TReadDto>())!;
    }

    protected async Task<HttpResponseMessage> DeleteAsync(int id)
    {
        return await Client.DeleteAsync($"{BaseUrl}/{id}");
    }

    protected async Task<HttpResponseMessage> GetByCategoryAsync(int categoryId)
    {
        return await Client.GetAsync($"{BaseUrl}/{categoryId}/books");
    }

    private async Task CreateLibrarianAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.UserManager<Api.Entities.ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.RoleManager<IdentityRole>>();

        await roleManager.CreateAsync(new IdentityRole(Roles.Librarian));
        await roleManager.CreateAsync(new IdentityRole(Roles.Member));

        var librarian = new ApplicationUser
        {
            UserName = LibrarianEmail,
            Email = LibrarianEmail
        };
        await userManager.CreateAsync(librarian, LibrarianPassword);
        await userManager.AddToRoleAsync(librarian, Roles.Librarian);
    }

    protected async Task<string> LoginAsync(string email, string password)
    {
        var loginDto = new LoginDto
        {
            Email = email,
            Password = password
        };
        var response = await Client.PostAsJsonAsync("/api/authentication/login", loginDto);
        await response.EnsureSuccessStatusCodeWithDetailsAsync();
        return await response.Content.ReadAsStringAsync();
    }
}

[TestFixture]
public class CategoriesTests: IntegrationTestBase
{
    protected override string DatabaseName => nameof(CategoriesTests);
    protected override string BaseUrl => "/api/categories";
    private const string CategoryNameMath = "Math";
    private const string CategoryNameBiography = "Biography";

    [Test]
    public async Task GetById_ShouldReturnCategory()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        var getResponse = await GetByIdAsync(createdCategory!.Id);

        Assert.That(getResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var fetchedCategory = await getResponse.ReadPayloadAsync<ReadCategoryDto>();
        Assert.That(fetchedCategory!.Name, Is.EqualTo(createdCategory.Name));
        Assert.That(fetchedCategory!.Id, Is.EqualTo(createdCategory.Id));
    }

    [Test]
    public async Task GetById_ShouldReturnNotFound()
    {
        var nonExistentCategoryId = 99;

        var getResponse = await GetByIdAsync(nonExistentCategoryId);

        Assert.That(getResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound));
        await getResponse.AssertThatProblemDetailsContain(nonExistentCategoryId.ToString());
    }

    [Test]
    public async Task Create_ShouldReturnCreated_WithCorrectData()
    {
        var createDto = new CreateCategoryDto
        {
            Name = CategoryNameMath
        };
        var response = await PostAsync(createDto);
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));
        var createdCategory = await response.ReadPayloadAsync<ReadCategoryDto>();

        Assert.That(createdCategory, Is.Not.Null);
        Assert.That(createdCategory!.Name, Is.EqualTo(createDto.Name));
        Assert.That(createdCategory!.Id, Is.GreaterThan(0));
        Assert.That(response.GetLocation(), Is.EqualTo($"{BaseUrl}/{createdCategory.Id}"));

        var getCategoryResponse = await GetByIdAsync(createdCategory!.Id);
        Assert.That(getCategoryResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var categoryAfterCreate = await getCategoryResponse.ReadPayloadAsync<ReadCategoryDto>();
        Assert.That(categoryAfterCreate!.Name, Is.EqualTo(createdCategory.Name));
    }

    [Test]
    public async Task Create_ShouldReturnConflict()
    {
        await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto
        {
            Name = CategoryNameMath
        });
        var createDto = new CreateCategoryDto
        {
            Name = CategoryNameMath
        };
        var response = await PostAsync(createDto);
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Conflict));
        await response.AssertThatProblemDetailsContain(CategoryNameMath);
    }

    [Test]
    public async Task Create_ShouldReturnBadRequest_WhenNameIsInvalid()
    {
        var createDto = new CreateCategoryDto
        {
            Name = string.Empty
        };
        var response = await PostAsync(createDto);
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        await response.AssertThatValidationErrorsContain("Name");
    }

    [Test]
    public async Task Update_ShouldReturnBadRequest_WhenNameIsInvalid()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        var createDto = new UpdateCategoryDto
        {
            Name = string.Empty
        };
        var response = await PutAsync(createDto, createdCategory!.Id);
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest));
        await response.AssertThatValidationErrorsContain("Name");
    }

    [Test]
    public async Task GetBooksByCategory_ShouldReturnNotFound_WhenCategoryDoesNotExist()
    {
        var nonExistentCategoryId = 99;
        var getResponse = await GetByCategoryAsync(nonExistentCategoryId);
        Assert.That(getResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound));
        await getResponse.AssertThatProblemDetailsContain(nonExistentCategoryId.ToString());
    }

    [Test]
    public async Task GetBooksByCategory_ShouldReturnBooks_ForThatCategoryOnly()
    {
        var createdCategory1 = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        var createdCategory2 = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameBiography });
       
        await _testDataFactory.CreateBooksAsync(createdCategory1!.Id, title: "Book1");
        await _testDataFactory.CreateBooksAsync(createdCategory1!.Id, title: "Book2");
        await _testDataFactory.CreateBooksAsync(createdCategory2!.Id, title: "Book3");
        await _testDataFactory.CreateBooksAsync(createdCategory2!.Id, title: "Book4");

        var getBooksByCategory1Response = await GetByCategoryAsync(createdCategory1!.Id);

        Assert.That(getBooksByCategory1Response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        var books = await getBooksByCategory1Response.ReadPayloadAsync<List<ReadBookDto>>();
        Assert.That(books, Is.Not.Null);
        Assert.That(books!.Select(b => b.Title), Is.EqualTo((IEnumerable<string>)["Book1", "Book2"]));
    }

    [Test]
    public async Task GetBooksByCategory_ShouldRespectPagination_AndSetResponseHeaders()
    {
        var createdCategory1 = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        
        for (int i = 0; i <= 4; i++)
        {
            await _testDataFactory.CreateBooksAsync(createdCategory1!.Id, title: $"Book{i + 1}");
        }

        var getBooksByCategory1Response = await Client.GetAsync($"{BaseUrl}/{createdCategory1!.Id}/books?pageNumber=2&pageSize=3");

        Assert.That(getBooksByCategory1Response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        var books = await getBooksByCategory1Response.ReadPayloadAsync<List<ReadBookDto>>();
        Assert.That(books, Is.Not.Null);
        Assert.That(books!.Select(b => b.Title), Is.EqualTo((IEnumerable<string>)["Book4", "Book5"]));
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Count").First(), Is.EqualTo("5"));
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Pages").First(), Is.EqualTo("2"));
    }

    [Test]
    public async Task GetBooksByCategory_ShouldReturnEmptyCollection_WhenCategoryHasNoBooks()
    {
        var createdCategory1 = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        var getBooksByCategory1Response = await Client.GetAsync($"{BaseUrl}/{createdCategory1!.Id}/books?pageNumber=2&pageSize=3");

        Assert.That(getBooksByCategory1Response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        var books = await getBooksByCategory1Response.ReadPayloadAsync<List<ReadBookDto>>();
        Assert.That(books, Is.Not.Null);
        Assert.That(books!.Count, Is.EqualTo(0));
        
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Count").First(), Is.EqualTo("0"));
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Pages").First(), Is.EqualTo("0"));
    }

    [Test]
    public async Task GetBooksByCategory_ShouldReturnEmptyCollection_WhenPageNumberExceeedsTotalPage()
    {
        var createdCategory1 = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        for (int i = 0; i <= 4; i++)
        {
            await _testDataFactory.CreateBooksAsync(createdCategory1!.Id, title: $"Book{i + 1}");
        }

        var getBooksByCategory1Response = await Client.GetAsync($"{BaseUrl}/{createdCategory1!.Id}/books?pageNumber=3&pageSize=3");

        Assert.That(getBooksByCategory1Response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));

        var books = await getBooksByCategory1Response.ReadPayloadAsync<List<ReadBookDto>>();
        Assert.That(books, Is.Not.Null);
        Assert.That(books!.Count, Is.EqualTo(0));
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Count").First(), Is.EqualTo("5"));
        Assert.That(getBooksByCategory1Response.Headers.GetValues("X-Total-Pages").First(), Is.EqualTo("2"));
    }

    [Test]
    public async Task Update_ShouldReturnUpdatedCategories()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        var updatedDto = new UpdateCategoryDto { Name = CategoryNameBiography };
        var updatedResponse = await PutAsync(updatedDto, createdCategory!.Id);

        Assert.That(updatedResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var updatedCategory = await updatedResponse.ReadPayloadAsync<ReadCategoryDto>();
        Assert.That(updatedCategory!.Name, Is.EqualTo(CategoryNameBiography));
        Assert.That(updatedCategory!.Id, Is.EqualTo(createdCategory.Id));
    }

    [Test]
    public async Task Update_ShouldReturnUpdatedCategories_IfNameRemainsTheSame()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        var updatedDto = new UpdateCategoryDto { Name = CategoryNameMath };
        var updatedResponse = await PutAsync(updatedDto, createdCategory!.Id);

        Assert.That(updatedResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var updatedCategory = await updatedResponse.ReadPayloadAsync<UpdateCategoryDto>();
        Assert.That(updatedCategory!.Name, Is.EqualTo(CategoryNameMath));

    }

    [Test]
    public async Task Update_ShouldReturnNotFound_WhenNoCategoryWithTheGivenIdExists()
    {
        var updatedDto = new UpdateCategoryDto { Name = CategoryNameBiography };
        var updatedResponse = await PutAsync(updatedDto, 99);

        Assert.That(updatedResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound));
        await updatedResponse.AssertThatProblemDetailsContain("99");

    }

    [Test]
    public async Task Update_ShouldReturnConflict_WhenNewNameIsTaken()
    {
        await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameBiography });
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });

        var updatedDto = new UpdateCategoryDto { Name = CategoryNameBiography };
        var updatedResponse = await PutAsync(updatedDto, createdCategory!.Id);

        Assert.That(updatedResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Conflict));
        await updatedResponse.AssertThatProblemDetailsContain(CategoryNameBiography);

        var getCategoryResponse = await GetByIdAsync(createdCategory!.Id);
        Assert.That(getCategoryResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var categoryAfterUpdate = await getCategoryResponse.ReadPayloadAsync<ReadCategoryDto>();
        Assert.That(categoryAfterUpdate!.Name, Is.EqualTo(createdCategory.Name));
    }

    [Test]
    public async Task Delete_ShouldReturnNoContent()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        var deleteResponse = await DeleteAsync(createdCategory.Id);
        Assert.That(deleteResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NoContent));

        var getResponse = await GetByIdAsync(createdCategory!.Id);
        Assert.That(getResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound));
    }

    [Test]
    public async Task Delete_ShouldReturnConflict_WhenCategoryHasBooks()
    {
        var createdCategory = await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        var createdAuthor = await _testDataFactory.CreateAuthorAsync();
        await _testDataFactory.CreateBooksAsync([createdAuthor!.Id], createdCategory!.Id);

        var deleteResponse = await DeleteAsync(createdCategory!.Id);

        Assert.That(deleteResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Conflict));
        await deleteResponse.AssertThatProblemDetailsContain(createdCategory!.Id.ToString());

        var getCategoryResponse = await GetByIdAsync(createdCategory!.Id);
        Assert.That(getCategoryResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var categoryAfterDelete = await getCategoryResponse.ReadPayloadAsync<ReadCategoryDto>();
        Assert.That(categoryAfterDelete!.Name, Is.EqualTo(createdCategory.Name));
    }

    [Test]
    public async Task Delete_ShouldReturnNotFound_WhenNoCategoryWithTheGivenIdExists()
    {
        var updatedDto = new UpdateCategoryDto { Name = CategoryNameBiography };
        var updatedResponse = await DeleteAsync(99);

        Assert.That(updatedResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound));
        await updatedResponse.AssertThatProblemDetailsContain("99");
    }

    [Test]
    public async Task Create_ShouldReturnAllCreatedCategories()
    {
        await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameMath });
        await CreateAsync<CreateCategoryDto, ReadCategoryDto>(new CreateCategoryDto { Name = CategoryNameBiography });

        var response = await GetAllAsync();
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var categories = await response.ReadPayloadAsync<List<ReadCategoryDto>>();
        Assert.That(categories, Is.Not.Null );
        Assert.That(categories!.Select(c => c.Name), Is.EqualTo((IEnumerable<string>)[CategoryNameBiography, CategoryNameMath]));
    }

    [Test]
    public async Task GetAll_ShouldReturnEmptyCollection()
    {
        var response = await GetAllAsync();
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK));
        var categories = await response.ReadPayloadAsync<List<ReadCategoryDto>>();
        Assert.That(categories, Is.Not.Null);
        Assert.That(categories!.Count, Is.EqualTo(0));
    }
}
