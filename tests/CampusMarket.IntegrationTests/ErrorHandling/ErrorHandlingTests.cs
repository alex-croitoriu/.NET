using System.Net;
using System.Net.Http.Json;
using System.Text;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using CampusMarket.Infrastructure.ErrorHandling;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.ErrorHandling;

// Errors that never reach ToProblem(): unexpected exceptions, unknown routes, bodies that cannot be read,
// and the Production-only HTTPS rules. Every one must still answer with a ProblemDetails body.
public sealed class ErrorHandlingTests : IntegrationTestBase
{
    private const string ProblemJson = "application/problem+json";
    private const string SecretMessage = "Connection string Data Source=/srv/secret.db is broken";

    private static readonly SuggestPriceRequest PriceRequest =
        new(ListingCategory.Laptop, ItemCondition.Good, 12, new ListPriceRequest(3000m, "RON"));

    [Fact]
    public async Task Given_HandlerThrows_When_Requesting_Then_Returns500ProblemWithoutExceptionDetails()
    {
        AuthenticateAs(TestIds.MemberId);
        Factory.Pricing.ThrowOnPredict = new InvalidOperationException(SecretMessage);

        var response = await Client.PostAsJsonAsync("/api/v1/listings/price-suggestion", PriceRequest, Json);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(SecretMessage, text);
        Assert.DoesNotContain(nameof(InvalidOperationException), text);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal(500, problem.Status);
        Assert.Equal(GlobalExceptionHandler.UnexpectedErrorTitle, problem.Title);
        Assert.Null(problem.Detail);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }

    [Fact]
    public async Task Given_UnknownRoute_When_Requesting_Then_Returns404Problem()
    {
        var response = await Client.GetAsync("/api/v1/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal(404, problem.Status);
        Assert.Equal("Not Found", problem.Title);
    }

    [Fact]
    public async Task Given_MalformedJsonBody_When_CreatingMember_Then_Returns400ProblemAndSavesNothing()
    {
        using var body = new StringContent("{\"displayName\": ", Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/v1/members", body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal(400, problem.Status);
        Assert.Equal("Bad Request", problem.Title);
        Assert.Equal(0, await QueryDbAsync(db => db.Members.CountAsync()));
    }

    [Fact]
    public async Task Given_ProductionAndPlainHttp_When_Requesting_Then_RedirectsToHttps()
    {
        using var production = Production();
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://campusmarket.test"),
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal(new Uri("https://campusmarket.test/api/v1/listings"), response.Headers.Location);
    }

    [Fact]
    public async Task Given_ProductionAndHttps_When_Requesting_Then_SendsHstsHeader()
    {
        using var production = Production();
        using var client = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://campusmarket.test"),
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("max-age=", Assert.Single(response.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task Given_NotProduction_When_RequestingOverPlainHttp_Then_NeitherRedirectsNorSendsHsts()
    {
        using var client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://campusmarket.test"),
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/v1/listings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Strict-Transport-Security"));
    }

    // HSTS skips localhost by default, hence the campusmarket.test host above.
    private WebApplicationFactory<Program> Production() =>
        Factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("https_port", "443");
        });
}
