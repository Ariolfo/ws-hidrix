using FluentAssertions;
using Reguemos.Application.Features.Auth.Commands.Login;

namespace Reguemos.Application.Tests;

/// <summary>El ingreso acepta correo o usuario.</summary>
public class LoginCommandValidatorTests
{
    private readonly LoginCommandValidator _validator = new();

    [Theory]
    [InlineData("ana@example.com")]
    [InlineData("ariolfoc")]
    [InlineData("ariolfoc2")]
    public void Accepts_Email_Or_UserName(string identifier)
    {
        var result = _validator.Validate(new LoginCommand
        {
            Email = identifier,
            Password = "clave",
        });

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ario lfo")]
    [InlineData("no-es-correo")]
    public void Rejects_Invalid_Identifier(string identifier)
    {
        var result = _validator.Validate(new LoginCommand
        {
            Email = identifier,
            Password = "clave",
        });

        result.IsValid.Should().BeFalse();
    }
}
