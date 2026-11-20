using CampusMarket.Features.Common;
using CampusMarket.Features.Listings.DeleteListing;
using CampusMarket.Features.Listings.PublishListing;
using CampusMarket.Features.Members.GetMembers;
using Microsoft.Extensions.DependencyInjection;

namespace CampusMarket.UnitTests.Features.Common;

public sealed class HandlerRegistrationTests
{
    [Fact]
    public void Given_EmptyServiceCollection_When_AddingHandlers_Then_All17HandlersAreRegisteredAsScoped()
    {
        var services = new ServiceCollection();

        services.AddHandlers();

        services.Should().HaveCount(17);
        services.Should().OnlyContain(descriptor => descriptor.Lifetime == ServiceLifetime.Scoped);
    }

    [Theory]
    [InlineData(typeof(ICommandHandler<PublishListingCommand, PublishListingResponse>), typeof(PublishListingHandler))]
    [InlineData(typeof(ICommandHandler<DeleteListingCommand>), typeof(DeleteListingHandler))]
    [InlineData(typeof(IQueryHandler<GetMembersQuery, GetMembersResponse>), typeof(GetMembersHandler))]
    public void Given_EmptyServiceCollection_When_AddingHandlers_Then_HandlerIsRegisteredForItsInterface(
        Type handlerInterface, Type handler)
    {
        var services = new ServiceCollection();

        services.AddHandlers();

        services.Should().ContainSingle(descriptor => descriptor.ServiceType == handlerInterface)
            .Which.ImplementationType.Should().Be(handler);
    }
}
