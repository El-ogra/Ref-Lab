using RefLab.Domain.Exceptions;
using RefLab.Domain.Identity;

namespace RefLab.Domain.Tests.Identity;

/// <summary>
/// The protected administrator account of the laboratory.
/// </summary>
public class ProtectedAccountPolicyTests
{
    [Fact]
    public void The_account_named_developer_is_protected()
    {
        var @operator = Operator.Create(1, "developer", "hash-placeholder");

        Assert.True(ProtectedAccountPolicy.IsProtected(@operator));
        Assert.True(ProtectedAccountPolicy.IsProtectedName("developer"));
        Assert.True(ProtectedAccountPolicy.IsProtectedName("Developer"));
        Assert.True(ProtectedAccountPolicy.IsProtectedName("  developer  "));
    }

    [Fact]
    public void Any_other_account_is_not_protected()
    {
        var @operator = Operator.Create(2, "bench.tech", "hash-placeholder");

        Assert.False(ProtectedAccountPolicy.IsProtected(@operator));
        Assert.False(ProtectedAccountPolicy.IsProtectedName("bench.tech"));
        Assert.False(ProtectedAccountPolicy.IsProtectedName(null));
        Assert.False(ProtectedAccountPolicy.IsProtectedName("  "));
    }

    [Fact]
    public void The_refusal_names_the_account()
    {
        var @operator = Operator.Create(1, "developer", "hash-placeholder");

        var exception = Assert.Throws<AuthorizationException>(() =>
            ProtectedAccountPolicy.EnsureMayBeModified(@operator, "Renaming the account"));

        Assert.Contains("developer", exception.Message, StringComparison.Ordinal);
        Assert.Contains("protected", exception.Message, StringComparison.Ordinal);
        Assert.Contains("Renaming the account", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void An_ordinary_account_may_be_modified()
    {
        var @operator = Operator.Create(2, "bench.tech", "hash-placeholder");

        ProtectedAccountPolicy.EnsureMayBeModified(@operator, "Renaming the account");
    }
}
