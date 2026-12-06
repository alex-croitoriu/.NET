using System.Net;
using System.Net.Http.Json;
using CampusMarket.Domain.Listings;
using CampusMarket.Features.Listings.SuggestPrice;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.IntegrationTests.Listings;

public sealed class SuggestPriceTests : IntegrationTestBase
{
    private const string Route = "/api/v1/listings/price-suggestion";
    private const string Disclaimer = "Suggestion only – the seller sets the price.";

    private static SuggestPriceRequest LaptopRequest(int ageInMonths = 12, string? currency = "RON") =>
        new(ListingCategory.Laptop, ItemCondition.Good, ageInMonths, new ListPriceRequest(3000m, currency));

    [Fact]
    public async Task Given_ValidRequest_When_SuggestingPrice_Then_Returns200WithSuggestionAndRange()
    {
        AuthenticateAs(TestIds.MemberId);

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(), Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<SuggestPriceResponse>(response);
        Assert.Equal(new SuggestPriceResponse(
            1500m, 1350m, 1650m, "RON", SuggestionBasis.Model, null,
            "synthetic", FakePricePredictor.ModelTrainedAt, Disclaimer), body);
    }

    [Fact]
    public async Task Given_CategoryWithFewSales_When_SuggestingPrice_Then_Returns200ColdStartWithWarning()
    {
        AuthenticateAs(TestIds.MemberId);
        var request = new SuggestPriceRequest(
            ListingCategory.Other, ItemCondition.Worn, 6, new ListPriceRequest(200m, "RON"));

        var response = await Client.PostAsJsonAsync(Route, request, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<SuggestPriceResponse>(response);
        Assert.Equal(100m, body.SuggestedPrice);
        Assert.Equal(90m, body.MinPrice);
        Assert.Equal(110m, body.MaxPrice);
        Assert.Equal(SuggestionBasis.ColdStart, body.Basis);
        Assert.Equal(
            "The model was trained on only 2 Other sales (at least 5 are needed), so this suggestion is a rough guess.",
            body.Warning);
    }

    [Fact]
    public async Task Given_RangeReachingAboveListPrice_When_SuggestingPrice_Then_MaxPriceIsTheListPrice()
    {
        AuthenticateAs(TestIds.MemberId);
        Factory.Pricing.RmseShare = 0.6m; // 75 ± 90 RON would reach 165, above the 150 RON list price
        var request = new SuggestPriceRequest(
            ListingCategory.ProblemSet, ItemCondition.New, 0, new ListPriceRequest(150m, "RON"));

        var response = await Client.PostAsJsonAsync(Route, request, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<SuggestPriceResponse>(response);
        Assert.Equal(75m, body.SuggestedPrice);
        Assert.Equal(0.01m, body.MinPrice);
        Assert.Equal(150m, body.MaxPrice);
    }

    [Fact]
    public async Task Given_NoCurrency_When_SuggestingPrice_Then_Returns200InRon()
    {
        AuthenticateAs(TestIds.MemberId);

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(currency: null), Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadBodyAsync<SuggestPriceResponse>(response);
        Assert.Equal("RON", body.Currency);
        Assert.Equal(1500m, body.SuggestedPrice);
    }

    [Fact]
    public async Task Given_UndefinedCategoryNumber_When_SuggestingPrice_Then_Returns400()
    {
        AuthenticateAs(TestIds.MemberId);
        var body = new { category = 99, condition = "Good", ageInMonths = 12, listPrice = new { amount = 3000m } };

        var response = await Client.PostAsJsonAsync(Route, body, Json);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Bad request", "Category has an invalid value.");
    }

    [Theory]
    [InlineData(241)]
    [InlineData(-1)]
    public async Task Given_AgeOutOfRange_When_SuggestingPrice_Then_Returns400(int ageInMonths)
    {
        AuthenticateAs(TestIds.MemberId);

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(ageInMonths), Json);

        await AssertProblemAsync(
            response, HttpStatusCode.BadRequest, "Bad request", "Age must be between 0 and 240 months.");
    }

    [Fact]
    public async Task Given_EuroListPrice_When_SuggestingPrice_Then_Returns400()
    {
        AuthenticateAs(TestIds.MemberId);

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(currency: "EUR"), Json);

        await AssertProblemAsync(
            response, HttpStatusCode.BadRequest, "Bad request", "Only RON is supported for price suggestions.");
    }

    [Fact]
    public async Task Given_MissingListPrice_When_SuggestingPrice_Then_Returns400()
    {
        AuthenticateAs(TestIds.MemberId);
        var request = new SuggestPriceRequest(ListingCategory.Laptop, ItemCondition.Good, 12, null);

        var response = await Client.PostAsJsonAsync(Route, request, Json);

        await AssertProblemAsync(
            response, HttpStatusCode.BadRequest, "Bad request", "List price must be greater than zero.");
    }

    [Fact]
    public async Task Given_NoToken_When_SuggestingPrice_Then_Returns401()
    {
        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(), Json);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_UnavailableModel_When_SuggestingPrice_Then_Returns503()
    {
        AuthenticateAs(TestIds.MemberId);
        Factory.Pricing.IsAvailable = false;

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(), Json);

        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "Service unavailable",
            "The price suggestion model is not available.");
    }

    [Fact]
    public async Task Given_ExistingListing_When_SuggestingPrice_Then_ListingIsUnchanged()
    {
        var seller = NewMember(TestIds.SellerId);
        var listing = NewListing(category: ListingCategory.Laptop, price: 2000m);
        listing.Publish();
        await SeedAsync(seller, listing);
        AuthenticateAs(seller.Id);

        var response = await Client.PostAsJsonAsync(Route, LaptopRequest(), Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = await QueryDbAsync(db => db.Listings.SingleAsync());
        Assert.Equal(listing.Id, saved.Id);
        Assert.Equal(Price(2000m), saved.AskingPrice);
        Assert.Equal(ListingStatus.Active, saved.Status);
        Assert.Equal(listing.Version, saved.Version);
    }
}
