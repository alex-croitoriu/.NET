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

        var member = Member.Create("  Ana Pop  ", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now, id).Value;

        member.Id.Should().Be(id);
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
        member.CreatedAt.Should().Be(Build.Now);
    }

    [Fact]
    public void Given_NoId_When_Creating_Then_IdIsGenerated()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now).Value;

        member.Id.Should().NotBeEmpty();
    }

    [Fact]
    public void Given_EmptyGuidId_When_Creating_Then_ReturnsValidation()
    {
        var result = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now, Guid.Empty);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("id cannot be an empty GUID.");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankDisplayName_When_Creating_Then_ReturnsValidation(string? displayName)
    {
        var result = Member.Create(displayName, Email.Create("ana@campus.ro").Value, "password-hash", Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName is required.");
    }

    [Fact]
    public void Given_DisplayNameLongerThan80Characters_When_Creating_Then_ReturnsValidation()
    {
        var displayName = new string('a', 81);

        var result = Member.Create(displayName, Email.Create("ana@campus.ro").Value, "password-hash", Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName must be at most 80 characters.");
    }

    [Fact]
    public void Given_NullEmail_When_Creating_Then_ReturnsValidation()
    {
        var result = Member.Create("Ana Pop", null, "password-hash", Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is required.");
    }

    [Fact]
    public void Given_ValidGoogleData_When_CreatingWithGoogle_Then_MemberHasGoogleSubjectAndNoPassword()
    {
        var id = TestIds.MemberId;

        var member = Member.CreateWithGoogle("  Ana Pop  ", Email.Create("ana@campus.ro").Value, Build.GoogleSubject, Build.Now, id).Value;

        member.Id.Should().Be(id);
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
        member.GoogleSubject.Should().Be(Build.GoogleSubject);
        member.PasswordHash.Should().BeNull();
        member.CreatedAt.Should().Be(Build.Now);
    }

    [Fact]
    public void Given_PasswordData_When_Creating_Then_GoogleSubjectIsNull()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now).Value;

        member.GoogleSubject.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankGoogleSubject_When_CreatingWithGoogle_Then_ReturnsValidation(string? googleSubject)
    {
        var result = Member.CreateWithGoogle("Ana Pop", Email.Create("ana@campus.ro").Value, googleSubject, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("GoogleSubject is required.");
    }

    [Fact]
    public void Given_GoogleSubjectLongerThan255Characters_When_CreatingWithGoogle_Then_ReturnsValidation()
    {
        var googleSubject = new string('1', 256);

        var result = Member.CreateWithGoogle("Ana Pop", Email.Create("ana@campus.ro").Value, googleSubject, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("GoogleSubject must be at most 255 characters.");
    }

    [Fact]
    public void Given_BlankDisplayName_When_CreatingWithGoogle_Then_ReturnsValidation()
    {
        var result = Member.CreateWithGoogle("   ", Email.Create("ana@campus.ro").Value, Build.GoogleSubject, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName is required.");
    }

    [Fact]
    public void Given_NoEmail_When_CreatingWithGoogle_Then_ReturnsValidation()
    {
        var result = Member.CreateWithGoogle("Ana Pop", null, Build.GoogleSubject, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is required.");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithValidData_Then_NameAndEmailChange()
    {
        var member = Build.NewMember();

        var result = member.Update("  Ana Ionescu ", Email.Create("ana.ionescu@campus.ro").Value);

        result.IsSuccess.Should().BeTrue();
        member.DisplayName.Should().Be("Ana Ionescu");
        member.Email.Value.Should().Be("ana.ionescu@campus.ro");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithBlankName_Then_ReturnsValidationAndMemberIsUnchanged()
    {
        var member = Build.NewMember();

        var result = member.Update("   ", Email.Create("other@campus.ro").Value);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("DisplayName is required.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public void Given_Member_When_UpdatingWithNullEmail_Then_ReturnsValidationAndMemberIsUnchanged()
    {
        var member = Build.NewMember();

        var result = member.Update("Ana Ionescu", null);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("Email is required.");
        member.DisplayName.Should().Be("Ana Pop");
        member.Email.Value.Should().Be("ana@campus.ro");
    }

    [Fact]
    public void Given_MemberWithOwnListing_When_CheckingCanBeDeleted_Then_ReturnsConflict()
    {
        var member = Build.NewMember();
        Listing[] listings = [Build.DraftListing(), Build.DraftListing(member.Id)];

        var result = member.CheckCanBeDeleted(listings);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Message.Should().Be("A member who still has listings cannot be deleted. Delete their listings first.");
    }

    [Fact]
    public void Given_OnlyOtherSellersListings_When_CheckingCanBeDeleted_Then_Succeeds()
    {
        var member = Build.NewMember();
        Listing[] listings = [Build.DraftListing(), Build.ActiveListing()];

        var result = member.CheckCanBeDeleted(listings);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_NoListings_When_CheckingCanBeDeleted_Then_Succeeds()
    {
        var member = Build.NewMember();

        var result = member.CheckCanBeDeleted([]);

        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void Given_PasswordHash_When_Creating_Then_PasswordHashIsKept()
    {
        var member = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, "password-hash", Build.Now).Value;

        member.PasswordHash.Should().Be("password-hash");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Given_BlankPasswordHash_When_Creating_Then_ReturnsValidation(string? passwordHash)
    {
        var result = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, passwordHash, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("PasswordHash is required.");
    }

    [Fact]
    public void Given_PasswordHashLongerThan256Characters_When_Creating_Then_ReturnsValidation()
    {
        var passwordHash = new string('h', 257);

        var result = Member.Create("Ana Pop", Email.Create("ana@campus.ro").Value, passwordHash, Build.Now);

        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        result.Error.Message.Should().Be("PasswordHash must be at most 256 characters.");
    }
}
