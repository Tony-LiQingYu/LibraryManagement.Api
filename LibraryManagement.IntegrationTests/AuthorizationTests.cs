using LibraryManagement.Api.DTOs.Users;
using System.Net.Http.Json;

namespace LibraryManagement.IntegrationTests;

[TestFixture]
internal class AuthorizationTests : IntegrationTestBase
{
    protected override string DatabaseName => nameof(AuthorizationTests);
    [TestCaseSource(nameof(ProtectedEndpoint))]
    public async Task ProtectedEndpoint_ShouldReturnUnauthorized_WhenNotAuthenticated(HttpMethod httpMethod, string url)
    {
        var anonymousClient = Factory.CreateClient();
        var response = await anonymousClient.SendAsync(new HttpRequestMessage(httpMethod, url));
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Unauthorized));
    }

    private static IEnumerable<TestCaseData> ProtectedEndpoint()
    {
        yield return new TestCaseData(HttpMethod.Post, "/api/categories");
        yield return new TestCaseData(HttpMethod.Put, "/api/categories/1");
        yield return new TestCaseData(HttpMethod.Delete, "/api/categories/1");
    }

    [TestCaseSource(nameof(ProtectedEndpoint))]
    public async Task ProtectedEndpoint_ShouldReturnForbidden_WhenAuthenticatedAsMember(HttpMethod httpMethod, string url)
    {
        const string MemberEmail = "lindalaoshi@yahoo.com";
        const string MemberPassword = "Zhang76*";
        RegisterMemberUserDto registerMemberUserDto = new RegisterMemberUserDto
        {
            FirstName = "Linda",
            LastName = "Zelnik",
            Email = MemberEmail,
            Password = MemberPassword
        };
        var memberClient = Factory.CreateClient();
        var register = await memberClient.PostAsJsonAsync("/api/authentication/register", registerMemberUserDto);
        Assert.That(register.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));
        string memberToken = await LoginAsync(MemberEmail, MemberPassword);
        memberClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", memberToken);
        var response = await memberClient.SendAsync(new HttpRequestMessage(httpMethod, url));
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Forbidden));
    }
}
