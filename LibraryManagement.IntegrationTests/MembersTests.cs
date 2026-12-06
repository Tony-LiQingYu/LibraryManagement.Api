using LibraryManagement.Api.DTOs.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http.Json;

namespace LibraryManagement.IntegrationTests;

[TestFixture]
internal class MembersTests : IntegrationTestBase
{
    protected override string DatabaseName => nameof(MembersTests);

    [Test]
    public async Task GetLoans_ShouldReturnForbidden_WhenMemberRequestsAnotherMemberLoans()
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
        using var memberClient = Factory.CreateClient();
        var register = await memberClient.PostAsJsonAsync("/api/authentication/register", registerMemberUserDto);
        Assert.That(register.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));

        const string MemberEmail2 = "woyoujishi@yahoo.com";
        const string MemberPassword2 = "Zhang76*";
        RegisterMemberUserDto registerMemberUserDto2 = new RegisterMemberUserDto
        {
            FirstName = "Kevin",
            LastName = "Raymond",
            Email = MemberEmail2,
            Password = MemberPassword2
        };
        var register2 = await memberClient.PostAsJsonAsync("/api/authentication/register", registerMemberUserDto2);
        Assert.That(register.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created));

        using var scope = Factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<Api.DataAccess.LibraryDbContext>();
        var member1 = await dbContext.Members.Where(m => m.FirstName == "Linda" && m.LastName == "Zelnik").FirstOrDefaultAsync();
        var member2 = await dbContext.Members.Where(m => m.FirstName == "Kevin" && m.LastName == "Raymond").FirstOrDefaultAsync();

        string memberToken = await LoginAsync(MemberEmail2, MemberPassword2);
        memberClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", memberToken);
        var response = await memberClient.GetAsync($"/api/members/{member1!.Id}/loans") ;
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Forbidden));

    }
}
