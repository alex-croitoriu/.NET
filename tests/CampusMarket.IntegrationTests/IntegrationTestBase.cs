using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.Domain.Reservations;
using CampusMarket.Features.Auth;
using CampusMarket.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.IntegrationTests;

public abstract class IntegrationTestBase : IDisposable
{
    protected static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    protected IntegrationTestBase() : this(new CampusMarketApiFactory())
    {
    }

    protected IntegrationTestBase(CampusMarketApiFactory factory)
    {
        Factory = factory;
        Client = Factory.CreateClient();
    }

    protected CampusMarketApiFactory Factory { get; }
    protected HttpClient Client { get; }

    protected void AuthenticateAs(Guid memberId)
    {
        var member = NewMember(memberId, "Test Member", "test.member@uaic.ro");
        var token = Factory.Services.GetRequiredService<IAccessTokenIssuer>().Issue(member);
        AuthenticateWithToken(token.Value);
    }

    protected void AuthenticateWithToken(string token) =>
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    // Test-data builders: the domain factories return Result<T>; test data is always valid, so unwrap here once.
    protected Member NewMember(
        Guid? id = null, string displayName = "Ana Pop", string email = "ana.pop@uaic.ro", string passwordHash = "password-hash") =>
        Member.Create(displayName, Email.Create(email).Value, passwordHash, Factory.Clock.GetUtcNow(), id ?? TestIds.MemberId).Value;

    protected Listing NewListing(
        Guid? id = null, string title = "Calculus I", ListingCategory category = ListingCategory.Textbook, decimal price = 45m,
        Guid? sellerId = null) =>
        Listing.Create(sellerId ?? TestIds.SellerId, title, "Barely used", category, ItemCondition.Good,
            Price(price), Factory.Clock.GetUtcNow(), id ?? TestIds.ListingId).Value;

    protected Reservation Reserve(Listing listing, Guid buyerId, int buyerActiveReservations = 0) =>
        listing.Reserve(buyerId, buyerActiveReservations, Factory.Clock.GetUtcNow()).Value;

    protected static Money Price(decimal amount, string currency = Money.DefaultCurrency) =>
        Money.Create(amount, currency).Value;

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
