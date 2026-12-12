using CampusMarket.Features.Auth;
using CampusMarket.Infrastructure.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace CampusMarket.IntegrationTests.Auth;

public sealed class GoogleSignInRegistrationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_NoClientId_When_ResolvingValidator_Then_GoogleSignInIsOff(string? clientId)
    {
        using var services = BuildServices(clientId);

        var validator = services.GetRequiredService<IGoogleIdTokenValidator>();

        Assert.IsType<UnconfiguredGoogleIdTokenValidator>(validator);
        Assert.False(validator.IsConfigured);
    }

    [Fact]
    public void Given_ClientId_When_ResolvingValidator_Then_GoogleSignInIsOn()
    {
        using var services = BuildServices("campusmarket-test.apps.googleusercontent.com");

        var validator = services.GetRequiredService<IGoogleIdTokenValidator>();

        Assert.IsType<GoogleIdTokenValidator>(validator);
        Assert.True(validator.IsConfigured);
    }

    private static ServiceProvider BuildServices(string? clientId)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Google:ClientId"] = clientId })
            .Build();

        return new ServiceCollection()
            .AddLogging()
            .AddSingleton<TimeProvider>(new FakeTimeProvider())
            .AddGoogleSignIn(configuration)
            .BuildServiceProvider();
    }
}
