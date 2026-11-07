using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CampusMarket.Domain.Members;
using CampusMarket.Features.Auth;
using CampusMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests;

public abstract class IntegrationTestBase : IDisposable
{
    protected static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected IntegrationTestBase()
    {
        Factory = new CampusMarketApiFactory();
        Client = Factory.CreateClient();
    }

    protected CampusMarketApiFactory Factory { get; }
    protected HttpClient Client { get; }

    protected void AuthenticateAs(Guid memberId)
    {
        var member = Member.Create(
            "Test Member", Email.Create("test.member@uaic.ro"), "password-hash", Factory.Clock.GetUtcNow(), memberId);
        var token = Factory.Services.GetRequiredService<IAccessTokenIssuer>().Issue(member);
        AuthenticateWithToken(token.Value);
    }

    protected void AuthenticateWithToken(string token) =>
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    protected async Task SeedAsync(params object[] entities)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    protected async Task<T> QueryDbAsync<T>(Func<CampusMarketDbContext, Task<T>> query)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CampusMarketDbContext>();
        return await query(db);
    }

    protected static async Task<T> ReadBodyAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    protected static async Task AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode status, string title, string detail)
    {
        Assert.Equal(status, response.StatusCode);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal((int)status, problem.Status);
        Assert.Equal(title, problem.Title);
        Assert.Equal(detail, problem.Detail);
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
