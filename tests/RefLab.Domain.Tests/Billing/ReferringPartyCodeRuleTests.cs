using RefLab.Domain.Billing;
using RefLab.Domain.Exceptions;
using RefLab.Domain.Rules;

namespace RefLab.Domain.Tests.Billing;

/// <summary>
/// The rules that govern the code of a party on the register.
/// </summary>
public sealed class ReferringPartyCodeRuleTests
{
    [Fact]
    public void The_first_code_of_an_empty_register_is_the_first_of_the_series()
    {
        var code = ReferringPartyCodeRule.NextCode(Array.Empty<string>());

        Assert.Equal("P001", code);
    }

    [Fact]
    public void The_generated_code_follows_the_highest_code_on_the_register()
    {
        var code = ReferringPartyCodeRule.NextCode(new[] { "P001", "P007", "CL-01" });

        Assert.Equal("P008", code);
    }

    [Fact]
    public void The_generated_code_does_not_repeat_a_code_of_the_register()
    {
        var codes = new[] { "P001", "P002" };

        var code = ReferringPartyCodeRule.NextCode(codes);

        Assert.DoesNotContain(code, codes);
    }

    [Fact]
    public void A_code_that_is_already_on_the_register_is_refused()
    {
        var exception = Assert.Throws<InvalidPaymentException>(() =>
            ReferringPartyCodeRule.EnsureUnique("CL-01", new[] { "CL-01", "CL-02" }));

        Assert.Contains("CL-01", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_code_that_is_not_on_the_register_is_accepted()
    {
        ReferringPartyCodeRule.EnsureUnique("CL-03", new[] { "CL-01", "CL-02" });
    }

    [Fact]
    public void A_code_is_compared_without_regard_to_case()
    {
        Assert.Throws<InvalidPaymentException>(() =>
            ReferringPartyCodeRule.EnsureUnique("cl-01", new[] { "CL-01" }));
    }

    [Fact]
    public void An_empty_code_is_refused()
    {
        Assert.Throws<InvalidPaymentException>(() =>
            ReferringPartyCodeRule.EnsureUnique("  ", Array.Empty<string>()));
    }
}
