using System.Net;
using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CampusMarket.IntegrationTests.OpenApi;

// The OpenAPI document and Swagger UI are served in Development only, so these tests switch the host to it.
// They keep the documentation consistent with the code: every slice is documented, and the lock shown in
// Swagger UI matches what the authorization middleware actually enforces.
public sealed class OpenApiDocumentTests : IntegrationTestBase
{
    private static readonly string[] HttpMethods = ["get", "post", "put", "delete", "patch"];

    // Mirrors the .AllowAnonymous() calls in Features/; AuthorizationTests proves the rest return 401 without a token.
    private static readonly HashSet<string> AnonymousOperations = ["Login", "LoginWithGoogle", "CreateMember", "GetListings", "GetListingById", "GetListingPhoto"];

    // Anonymous routes that answer 401 for bad credentials.
    private static readonly HashSet<string> AnonymousOperationsWith401 = ["Login", "LoginWithGoogle"];

    private HttpClient DevelopmentClient() =>
        Factory.WithWebHostBuilder(builder => builder.UseEnvironment("Development")).CreateClient();

    private static List<(string Path, string Method, JsonElement Operation)> GetOperations(JsonDocument document) =>
        document.RootElement.GetProperty("paths").EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject()
                .Where(op => HttpMethods.Contains(op.Name))
                .Select(op => (path.Name, op.Name, op.Value)))
            .ToList();

    private async Task<JsonDocument> GetDocumentAsync()
    {
        using var client = DevelopmentClient();
        var response = await client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Given_Development_When_GettingSwaggerUi_Then_Returns200WithHtml()
    {
        using var client = DevelopmentClient();

        var response = await client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Given_NotDevelopment_When_GettingDocumentation_Then_Returns404()
    {
        var document = await Client.GetAsync("/openapi/v1.json");
        var ui = await Client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.NotFound, document.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ui.StatusCode);
    }

    [Fact]
    public async Task Given_Document_When_ReadingInfo_Then_DescribesApiAndBearerScheme()
    {
        using var document = await GetDocumentAsync();
        var root = document.RootElement;

        Assert.Equal("CampusMarket API", root.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", root.GetProperty("info").GetProperty("version").GetString());

        var bearer = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());

        var tags = root.GetProperty("tags").EnumerateArray()
            .ToDictionary(t => t.GetProperty("name").GetString()!, t => t.GetProperty("description").GetString());
        Assert.Equal(["Auth", "Listings", "Members", "Reservations"], tags.Keys.Order());
        Assert.All(tags.Values, description => Assert.False(string.IsNullOrWhiteSpace(description)));
    }

    [Fact]
    public async Task Given_Document_When_ListingOperations_Then_EverySliceEndpointIsDocumentedOnce()
    {
        var slices = typeof(Program).Assembly.GetTypes()
            .Where(t => t is { IsAbstract: true, IsSealed: true } && t.Name.EndsWith("Endpoint", StringComparison.Ordinal)
                        && t.GetMethod("Map", BindingFlags.Public | BindingFlags.Static) is not null)
            .Select(t => t.Name[..^"Endpoint".Length])
            .Order()
            .ToList();

        using var document = await GetDocumentAsync();
        var operationIds = GetOperations(document)
            .Select(o => o.Operation.GetProperty("operationId").GetString()!)
            .Order()
            .ToList();

        Assert.NotEmpty(slices);
        Assert.Equal(slices, operationIds);
    }

    [Fact]
    public async Task Given_Document_When_ReadingOperations_Then_EachHasSummaryDescriptionTagAndVersionedPath()
    {
        using var document = await GetDocumentAsync();

        Assert.All(GetOperations(document), o =>
        {
            Assert.StartsWith("/api/v1/", o.Path);
            Assert.False(string.IsNullOrWhiteSpace(o.Operation.GetProperty("summary").GetString()), $"{o.Method} {o.Path} has no summary");
            Assert.False(string.IsNullOrWhiteSpace(o.Operation.GetProperty("description").GetString()), $"{o.Method} {o.Path} has no description");
            Assert.Single(o.Operation.GetProperty("tags").EnumerateArray());
        });
    }

    [Fact]
    public async Task Given_Document_When_ReadingSecurity_Then_OnlyProtectedOperationsRequireBearerAndDocument401()
    {
        using var document = await GetDocumentAsync();

        Assert.All(GetOperations(document), o =>
        {
            var id = o.Operation.GetProperty("operationId").GetString()!;
            var secured = o.Operation.TryGetProperty("security", out var security)
                          && security.EnumerateArray().Any(r => r.TryGetProperty("Bearer", out _));
            var responses = o.Operation.GetProperty("responses");

            if (AnonymousOperations.Contains(id))
            {
                Assert.False(secured, $"{id} is anonymous but documented as needing a token");
                if (!AnonymousOperationsWith401.Contains(id))
                    Assert.False(responses.TryGetProperty("401", out _), $"{id} is anonymous but documents 401");
            }
            else
            {
                Assert.True(secured, $"{id} needs a token but is not documented as secured");
                Assert.True(responses.TryGetProperty("401", out _), $"{id} needs a token but does not document 401");
            }
        });
    }

    [Fact]
    public async Task Given_Document_When_ReadingErrorResponses_Then_TheyUseProblemDetails()
    {
        using var document = await GetDocumentAsync();

        Assert.All(GetOperations(document), o =>
        {
            foreach (var response in o.Operation.GetProperty("responses").EnumerateObject().Where(r => r.Name.StartsWith('4')))
            {
                // ToProblem() for business failures, UseStatusCodePages for the JWT middleware's 401.
                Assert.True(response.Value.TryGetProperty("content", out var content),
                    $"{o.Method} {o.Path} {response.Name} documents no body");
                Assert.True(content.TryGetProperty("application/problem+json", out _),
                    $"{o.Method} {o.Path} {response.Name} is not problem details");
            }
        });
    }
}
