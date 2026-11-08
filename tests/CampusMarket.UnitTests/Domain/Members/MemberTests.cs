using CampusMarket.Domain.Common;
using CampusMarket.Domain.Listings;
using CampusMarket.Domain.Members;
using CampusMarket.UnitTests.TestData;

namespace CampusMarket.UnitTests.Domain.Members;

public sealed class MemberTests
{
    [Fact]
    public void Given_ValidDataAndId_When_Creating_Then_NameIsTrimmedAndIdAndCreatedAtAreKept()
    {
        var id = TestIds.MemberId;

        var member = Member.Create("  Ana Pop  ", Email.Create("ana@campus.ro"), "password-hash", Build.Now, id);

        member.Id.Should().Be(id);
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
        member.CreatedAt.Should().Be(Build.Now);
    }

    [Fact]
    public void Given_NoId_When_Creating_Then_IdIsGenerated()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana@campus.ro"), "password-hash", Build.Now);

        member.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_EmptyGuidId_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Member.Create("Ana Pop", Email.Create("ana@campus.ro"), "password-hash", Build.Now, Guid.Empty);

        act.Should().Throw<DomainException>().WithMessage("id cannot be an empty GUID.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankDisplayName_When_Creating_Then_ThrowsDomainException(string? displayName)
    {
        var act = () => Member.Create(displayName, Email.Create("ana@campus.ro"), "password-hash", Build.Now);

        act.Should().Throw<DomainException>().WithMessage("DisplayName is required.");
    }

    [Fact]
    public void Given_DisplayNameLongerThan80Characters_When_Creating_Then_ThrowsDomainException()
    {
        var displayName = new string('a', 81);

        var act = () => Member.Create(displayName, Email.Create("ana@campus.ro"), "password-hash", Build.Now);

        act.Should().Throw<DomainException>().WithMessage("DisplayName must be at most 80 characters.");
    }

    [Fact]
    public void Given_NullEmail_When_Creating_Then_ThrowsDomainException()
    {
        var act = () => Member.Create("Ana Pop", null, "password-hash", Build.Now);

        act.Should().Throw<DomainException>().WithMessage("Email is required.");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithValidData_Then_NameAndEmailChange()
    {
        var member = Build.NewMember();

        member.Update("  Ana Ionescu ", Email.Create("ana.ionescu@campus.ro"));

        member.DisplayName.Should().Be("Ana Ionescu");
        member.Email.Value.Should().Be("ana.ionescu@campus.ro");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithBlankName_Then_ThrowsAndMemberIsUnchanged()
    {
        var member = Build.NewMember();

        var act = () => member.Update("   ", Email.Create("other@campus.ro"));

        act.Should().Throw<DomainException>().WithMessage("DisplayName is required.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithNullEmail_Then_ThrowsAndMemberIsUnchanged()
    {
        var member = Build.NewMember();

        var act = () => member.Update("Ana Ionescu", null);

        act.Should().Throw<DomainException>().WithMessage("Email is required.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public void Given_MemberWithOwnListing_When_EnsuringCanBeRemoved_Then_ThrowsDomainException()
    {
        var member = Build.NewMember();
        Listing[] listings = [Build.DraftListing(), Build.DraftListing(member.Id)];

        var act = () => member.EnsureCanBeRemoved(listings);

        act.Should().Throw<DomainException>()
            .WithMessage("A member who still has listings cannot be deleted. Delete their listings first.");
    }

    [Fact]
    public void Given_OnlyOtherSellersListings_When_EnsuringCanBeRemoved_Then_DoesNotThrow()
    {
        var member = Build.NewMember();
        Listing[] listings = [Build.DraftListing(), Build.ActiveListing()];

        var act = () => member.EnsureCanBeRemoved(listings);

        act.Should().NotThrow();
    }

    [Fact]
    public void Given_NoListings_When_EnsuringCanBeRemoved_Then_DoesNotThrow()
    {
        var member = Build.NewMember();

        var act = () => member.EnsureCanBeRemoved([]);

        act.Should().NotThrow();
    }

    [Fact]
    public void Given_PasswordHash_When_Creating_Then_PasswordHashIsKept()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana@campus.ro"), "password-hash", Build.Now);

        member.PasswordHash.Should().Be("password-hash");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankPasswordHash_When_Creating_Then_ThrowsDomainException(string? passwordHash)
    {
        var act = () => Member.Create("Ana Pop", Email.Create("ana@campus.ro"), passwordHash, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("PasswordHash is required.");
    }

    [Fact]
    public void Given_PasswordHashLongerThan256Characters_When_Creating_Then_ThrowsDomainException()
    {
        var passwordHash = new string('h', 257);

        var act = () => Member.Create("Ana Pop", Email.Create("ana@campus.ro"), passwordHash, Build.Now);

        act.Should().Throw<DomainException>().WithMessage("PasswordHash must be at most 256 characters.");
    }
}
