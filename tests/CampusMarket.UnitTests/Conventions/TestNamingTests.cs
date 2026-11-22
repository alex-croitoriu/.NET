using System.Reflection;
using System.Text.RegularExpressions;

namespace CampusMarket.UnitTests.Conventions;

// Enforces the Given_<state>_When_<action>_Then_<expected> rule for every test in this project,
// so a misnamed test fails the build instead of waiting for a code review.
public sealed partial class TestNamingTests
{
    [GeneratedRegex("^Given_[A-Za-z0-9]+_When_[A-Za-z0-9]+_Then_[A-Za-z0-9]+$")]
    private static partial Regex TestName();

    [Fact]
    public void Given_UnitTestAssembly_When_ReadingTestMethodNames_Then_AllFollowGivenWhenThen()
    {
        var testMethods = typeof(TestNamingTests).Assembly.GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<FactAttribute>().Any());

        var misnamed = testMethods
            .Where(method => !TestName().IsMatch(method.Name))
            .Select(method => $"{method.DeclaringType!.Name}.{method.Name}");

        misnamed.Should().BeEmpty();
    }
}
