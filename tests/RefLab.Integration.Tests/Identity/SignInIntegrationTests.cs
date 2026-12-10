using RefLab.Application.Abstractions;
using RefLab.Application.Common;
using RefLab.Application.Features.Identity;
using RefLab.Domain.Identity;
using RefLab.Infrastructure.Security;
using RefLab.Integration.Tests.Integration;

namespace RefLab.Integration.Tests.Identity;

/// <summary>
/// The sign-in through the real pipeline.
/// </summary>
/// <remarks>
/// The tests below run the sign-in against the real database, with the real
/// password hasher and through the real MediatR pipeline. A valid sign-in
/// must succeed, and every invalid sign-in must be refused in the same way,
/// so that the screen cannot be used to discover which operator names exist.
/// </remarks>
public sealed class SignInIntegrationTests : IClassFixture<IntegrationTestHostFixture>
{
    private readonly IntegrationTestHostFixture _fixture;

    /// <summary>Initialises a new test class.</summary>
    /// <param name="fixture">The fixture that stands up the application.</param>
    public SignInIntegrationTests(IntegrationTestHostFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>The host under test.</summary>
    private IntegrationTestHost Host => _fixture.Host;

    [Fact]
    public async Task A_valid_sign_in_succeeds()
    {
        var result = await Host.Mediator.Send(
            new SignInCommand(_fixture.OperatorName, SyntheticData.OperatorPassword));

        Assert.Equal(_fixture.OperatorName, result.Operator.Name);
        Assert.True(result.Operator.IsActive);
    }

    [Fact]
    public async Task An_unknown_operator_is_refused_with_the_sign_in_failure_message()
    {
        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Host.Mediator.Send(new SignInCommand(
                $"p6.nobody.{SyntheticData.Unique()}",
                SyntheticData.OperatorPassword)));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task A_wrong_password_is_refused_with_the_sign_in_failure_message()
    {
        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Host.Mediator.Send(new SignInCommand(
                _fixture.OperatorName,
                "P6-Wrong-Password-2026")));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task An_inactive_account_is_refused_with_the_sign_in_failure_message()
    {
        var name = await SeedInactiveOperatorAsync();

        var exception = await Assert.ThrowsAsync<ForbiddenException>(() =>
            Host.Mediator.Send(new SignInCommand(name, SyntheticData.OperatorPassword)));

        Assert.Equal(SignInCommand.FailureMessage, exception.Message);
    }

    [Fact]
    public async Task Every_invalid_sign_in_is_refused_in_the_same_way()
    {
        var unknown = await CaptureAsync(() => Host.Mediator.Send(new SignInCommand(
            $"p6.nobody.{SyntheticData.Unique()}",
            SyntheticData.OperatorPassword)));

        var wrongPassword = await CaptureAsync(() => Host.Mediator.Send(new SignInCommand(
            _fixture.OperatorName,
            "P6-Wrong-Password-2026")));

        var inactiveName = await SeedInactiveOperatorAsync();

        var inactive = await CaptureAsync(() => Host.Mediator.Send(new SignInCommand(
            inactiveName,
            SyntheticData.OperatorPassword)));

        Assert.Equal(typeof(ForbiddenException), unknown.GetType());
        Assert.Equal(unknown.GetType(), wrongPassword.GetType());
        Assert.Equal(unknown.GetType(), inactive.GetType());

        Assert.Equal(unknown.Message, wrongPassword.Message);
        Assert.Equal(unknown.Message, inactive.Message);
    }

    private async Task<string> SeedInactiveOperatorAsync()
    {
        var id = SyntheticData.NextOperatorId();
        var name = $"p6.inactive.{id}";

        var @operator = Operator.Create(
            id,
            name,
            new Pbkdf2PasswordHasher().Hash(SyntheticData.OperatorPassword),
            "Inactive integration operator");

        @operator.SetActive(false);

        var unitOfWork = (IUnitOfWork)Host.Context;

        unitOfWork.Add(@operator);

        await unitOfWork.SaveChangesAsync();

        return name;
    }

    private static async Task<Exception> CaptureAsync(Func<Task> operation) =>
        await Assert.ThrowsAsync<ForbiddenException>(operation);
}
