using CampusMarket.Features.Common;

namespace CampusMarket.UnitTests.Features.Common;

public sealed class PagingTests
{
    [Theory]
    [InlineData(0, 20)]
    [InlineData(-1, 20)]
    [InlineData(int.MinValue, 20)]
    public void Given_PageBelow1_When_Validating_Then_ReturnsPageMessage(int page, int pageSize)
    {
        var message = Paging.Validate(page, pageSize);

        message.Should().Be("page must be 1 or greater.");
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    [InlineData(1, 101)]
    public void Given_PageSizeOutOfRange_When_Validating_Then_ReturnsPageSizeMessage(int page, int pageSize)
    {
        var message = Paging.Validate(page, pageSize);

        message.Should().Be("pageSize must be between 1 and 100.");
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 100)]
    [InlineData(5, 20)]
    public void Given_ValidPaging_When_Validating_Then_ReturnsNull(int page, int pageSize)
    {
        var message = Paging.Validate(page, pageSize);

        message.Should().BeNull();
    }

    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(3, 20, 40)]
    [InlineData(2, 100, 100)]
    public void Given_NormalPaging_When_ComputingSkip_Then_ReturnsItemsBeforePage(int page, int pageSize, int expected)
    {
        var skip = Paging.Skip(page, pageSize);

        skip.Should().Be(expected);
    }

    [Fact]
    public void Given_HugePage_When_ComputingSkip_Then_ClampsToIntMaxValue()
    {
        var skip = Paging.Skip(int.MaxValue, 100);

        skip.Should().Be(int.MaxValue);
    }
}
