using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace LibraryManagement.IntegrationTests.Utils;

public static class HttpResponseMessageExtensions
{
    public static async Task EnsureSuccessStatusCodeWithDetailsAsync(this HttpResponseMessage message)
    {
        if (!message.IsSuccessStatusCode) 
        {
            var content = await message.Content.ReadAsStringAsync();
            Assert.Fail($"Request failed with status {message.StatusCode}: {content}");
        }
    }
    public static async Task<T?> ReadPayloadAsync<T>(this HttpResponseMessage response)
    {
        return await response.Content.ReadFromJsonAsync<T>();
    }
    public static string? GetLocation(this HttpResponseMessage createResponse)
    {
        return createResponse.Headers.Location?.AbsolutePath.ToString();
    }

    public static async Task AssertThatProblemDetailsContain(this HttpResponseMessage response, string message)
    {
        var problemDetails = await response.ReadPayloadAsync<ProblemDetails>();
        Assert.That(problemDetails!.Detail, Is.Not.Null);
        Assert.That(problemDetails!.Detail, Does.Contain(message));
    }

    public static async Task AssertThatValidationErrorsContain(this HttpResponseMessage response, string propertyName)
    {
        var problemDetails = await response.ReadPayloadAsync<HttpValidationProblemDetails>();
        Assert.That(problemDetails!.Errors, Is.Not.Null);
        Assert.That(problemDetails!.Errors, Does.ContainKey(propertyName));
    }
}
