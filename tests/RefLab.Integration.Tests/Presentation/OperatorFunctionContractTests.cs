using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The operator functions that the baseline implemented and that no screen
/// could invoke.
/// </summary>
/// <remarks>
/// <para>
/// Six implemented operations had no control: the commission calculation, the
/// default account type, the accession identifier, the patient picture, the
/// additional differential result and the recorded sample withdrawal. The
/// commands existed, the handlers existed and the tests passed, and an
/// operator could not press any of them.
/// </para>
/// <para>
/// The check below reads the views as source, because the presentation
/// assembly targets Windows and cannot be loaded from this test project.
/// </para>
/// </remarks>
public sealed class OperatorFunctionContractTests
{
    /// <summary>The command and the view that hosts it.</summary>
    public static TheoryData<string, string> OperatorFunctions => new()
    {
        { "ComputeCommissionCommand", "AccountingView.xaml" },
        { "SetDefaultAccountTypeCommand", "AccountingView.xaml" },
        { "AllocateIdentifierCommand", "PatientWorkView.xaml" },
        { "AttachPictureCommand", "PatientWorkView.xaml" },
        { "SaveAdditionalResultCommand", "PatientWorkView.xaml" },
        { "RecordDispositionCommand", "SendOutQueueView.xaml" },
    };

    [Theory]
    [MemberData(nameof(OperatorFunctions))]
    public void The_operator_function_is_bound_in_its_hosting_view(string command, string view)
    {
        var source = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "Views", view));

        Assert.Matches(
            new Regex(
                "Command\\s*=\\s*\"\\{Binding\\s+" + Regex.Escape(command) + "\\b",
                RegexOptions.Singleline),
            source);
    }

    [Fact]
    public void The_accounting_screen_sends_the_account_type_from_its_own_field()
    {
        var viewModel = ReadRepositoryFile(Path.Combine(
            "src",
            "RefLab.Presentation",
            "ViewModels",
            "AccountingViewModel.cs"));

        // The setting is written from its own field, and never from the
        // comment of the payment.
        Assert.Contains("new SetDefaultAccountTypeCommand(DefaultAccountType.Trim())", viewModel, StringComparison.Ordinal);
        Assert.DoesNotContain("new SetDefaultAccountTypeCommand(Comment)", viewModel, StringComparison.Ordinal);

        var view = ReadRepositoryFile(Path.Combine("src", "RefLab.Presentation", "Views", "AccountingView.xaml"));

        Assert.Contains("Text=\"{Binding DefaultAccountType", view, StringComparison.Ordinal);
    }

    [Fact]
    public void The_derivation_panel_has_no_clear_command()
    {
        var panel = ReadRepositoryFile(Path.Combine(
            "src",
            "RefLab.Presentation",
            "ViewModels",
            "Panels",
            "DerivationPanelViewModel.cs"));

        // The reference documents no clear action, so the command was
        // removed rather than bound to a control.
        Assert.DoesNotContain("ClearCommand", panel, StringComparison.Ordinal);
        Assert.DoesNotContain("private void Clear()", panel, StringComparison.Ordinal);
    }

    private static string ReadRepositoryFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RefLab.sln")))
            {
                return File.ReadAllText(Path.Combine(directory.FullName, relativePath));
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "The repository root was not found: no RefLab.sln above " + AppContext.BaseDirectory + ".");
    }
}
