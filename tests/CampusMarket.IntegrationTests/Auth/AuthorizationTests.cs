using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Reservations;
using CampusMarket.Infrastructure.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CampusMarket.IntegrationTests.Auth;

public sealed class AuthorizationTests : IntegrationTestBase
{
    private static readonly Guid ReservationId = Guid.Parse("55555555-5555-5555-5555-555555555551");

    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "POST", "/api/v1/listings" },
        { "PUT", $"/api/v1/listings/{TestIds.ListingId}" },
        { "DELETE", $"/api/v1/listings/{TestIds.ListingId}" },
        { "POST", $"/api/v1/listings/{TestIds.ListingId}/publish" },
        { "POST", $"/api/v1/listings/{TestIds.ListingId}/reservations" },
        { "POST", $"/api/v1/listings/{TestIds.ListingId}/confirm-sale" },
        { "POST", $"/api/v1/listings/{TestIds.ListingId}/photos" },
        { "DELETE", $"/api/v1/listings/{TestIds.ListingId}/photos/{TestIds.UnknownId}" },
        { "POST", "/api/v1/listings/price-suggestion" },
        { "GET", "/api/v1/members" },
        { "GET", $"/api/v1/members/{TestIds.MemberId}" },
        { "PUT", $"/api/v1/members/{TestIds.MemberId}" },
        { "DELETE", $"/api/v1/members/{TestIds.MemberId}" },
        { "GET", $"/api/v1/members/{TestIds.MemberId}/reservations" },
        { "DELETE", $"/api/v1/reservations/{ReservationId}" },
        { "GET", "/api/v1/auth/me" }
    };

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Given_NoToken_When_CallingProtectedRoute_Then_Returns401AndDatabaseIsUnchanged(string method, string route)
    {
        var reservationId = await SeedMemberAndReservedListingAsync();

        var response = await Client.SendAsync(NewRequest(method, route));

        await AssertChallengedAsync(response);
        await AssertDatabaseUnchangedAsync(reservationId);
    }

    [Fact]
    public async Task Given_ExpiredToken_When_CallingProtectedRoute_Then_Returns401()
    {
        var reservationId = await SeedMemberAndReservedListingAsync();
        AuthenticateAs(TestIds.MemberId);
        Factory.Clock.Advance(TimeSpan.FromMinutes(60));

        var response = await Client.GetAsync("/api/v1/auth/me");

        await AssertChallengedAsync(response);
        await AssertDatabaseUnchangedAsync(reservationId);
    }

    [Fact]
    public async Task Given_TokenSignedWithWrongKey_When_CallingProtectedRoute_Then_Returns401()
    {
        var reservationId = await SeedMemberAndReservedListingAsync();
        AuthenticateWithToken(TokenSignedWithWrongKey(TestIds.MemberId));

        var response = await Client.GetAsync("/api/v1/auth/me");

        await AssertChallengedAsync(response);
        await AssertDatabaseUnchangedAsync(reservationId);
    }

    private async Task<Guid> SeedMemberAndReservedListingAsync()
    {
        var member = NewMember();
        var listing = NewListing();
        listing.Publish();
        var reservation = Reserve(listing, member.Id);
        await SeedAsync(member, listing);
        return reservation.Id;
    }

    private static HttpRequestMessage NewRequest(string method, string route)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), route);
        // The upload route only accepts multipart/form-data: routing answers any other body with 415 before auth runs.
        if (method is "POST" && route.EndsWith("/photos", StringComparison.Ordinal))
            request.Content = new MultipartFormDataContent { { new ByteArrayContent([0xFF, 0xD8, 0xFF]), "file", "photo.jpg" } };
        else if (method is "POST" or "PUT")
            request.Content = JsonContent.Create(new { });
        return request;
    }

    private static async Task AssertChallengedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
        // The JWT middleware writes no body; UseStatusCodePages gives it the API's ProblemDetails shape.
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await ReadBodyAsync<ProblemDetails>(response);
        Assert.Equal(401, problem.Status);
        Assert.Equal("Unauthorized", problem.Title);
    }

    private async Task AssertDatabaseUnchangedAsync(Guid reservationId)
    {
        var member = await QueryDbAsync(db => db.Members.SingleAsync());
        Assert.Equal(TestIds.MemberId, member.Id);
        Assert.Equal("Ana Pop", member.DisplayName);

        var listing = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(ListingStatus.Reserved, listing.Status);
        Assert.Equal(3, listing.Version);
        var reservation = Assert.Single(listing.Reservations);
        Assert.Equal(reservationId, reservation.Id);
        Assert.Equal(ReservationStatus.Active, reservation.Status);
    }

    private string TokenSignedWithWrongKey(Guid memberId)
    {
        var jwt = Factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var now = Factory.Clock.GetUtcNow();
        var wrongKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("a-different-key-that-the-api-does-not-trust"));

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, memberId.ToString())]),
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = now.AddMinutes(jwt.ExpiryMinutes).UtcDateTime,
            SigningCredentials = new SigningCredentials(wrongKey, SecurityAlgorithms.HmacSha256)
        });
    }
}
