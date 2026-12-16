using FluentAssertions;
using Reguemos.Application.Services;

namespace Reguemos.Application.Tests;

/// <summary>Pruebas del usuario sugerido en el registro.</summary>
public class UserNameSuggesterTests
{
    [Theory]
    [InlineData("Ariolfo Camacho", "ariolfoc")]
    [InlineData("  ariolfo   camacho vargas ", "ariolfoc")]
    [InlineData("María López", "marial")]
    public void FromFullName_UsesGivenNameAndSurnameInitial(string fullName, string expected)
    {
        UserNameSuggester.FromFullName(fullName).Should().Be(expected);
    }

    [Fact]
    public void WithSuffix_StartsAtTwo()
    {
        UserNameSuggester.WithSuffix("ariolfoc", 1).Should().Be("ariolfoc");
        UserNameSuggester.WithSuffix("ariolfoc", 2).Should().Be("ariolfoc2");
    }
}
