using System.Text.RegularExpressions;

namespace RefLab.Application.Tests.Architecture;

/// <summary>
/// Every command of a view model is bound in the view that hosts it.
/// </summary>
/// <remarks>
/// <para>
/// A generated command that no view binds is a control the laboratory cannot
/// press: the operation exists, the handler exists, the test passes, and the
/// operator never sees it. Six such operations on the accounting, patient-work
/// and send-out screens were the largest single gap between the reference
/// system and the product.
/// </para>
/// <para>
/// The guard pairs every view model with the view that hosts it and checks the
/// commands of that view model in that view, so that a command is not excused
/// by a command of the same name in another screen.
/// </para>
/// </remarks>
public class CommandReachabilityTests
{
    /// <summary>
    /// The view that hosts each view model, relative to the presentation
    /// project.
    /// </summary>
    /// <remarks>
    /// The table is explicit, so that a new view model cannot be added
    /// without saying which view hosts it.
    /// </remarks>
    private static readonly IReadOnlyDictionary<string, string> HostViews =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AboutViewModel"] = "Views/AboutView.xaml",
            ["AccountingViewModel"] = "Views/AccountingView.xaml",
            ["AuditViewModel"] = "Views/AuditView.xaml",
            ["CatalogueAdministrationViewModel"] = "Views/CatalogueAdministrationView.xaml",
            ["CataloguePanelViewModel"] = "Views/Controls/CataloguePanelControl.xaml",
            ["LaboratorySettingsViewModel"] = "Views/LaboratorySettingsView.xaml",
            ["MicrobiologyViewModel"] = "Views/MicrobiologyView.xaml",
            ["OperatorAdministrationViewModel"] = "Views/OperatorAdministrationView.xaml",
            ["PartiesPricingViewModel"] = "Views/PartiesPricingView.xaml",
            ["PatientPanelViewModel"] = "Views/Controls/PatientPanelControl.xaml",
            ["PatientWorkViewModel"] = "Views/PatientWorkView.xaml",
            ["ReceptionViewModel"] = "Views/ReceptionView.xaml",
            ["ReportSetupViewModel"] = "Views/ReportSetupView.xaml",
            ["SendOutQueueViewModel"] = "Views/SendOutQueueView.xaml",
            ["ShellViewModel"] = "MainWindow.xaml",
            ["SignInViewModel"] = "Views/SignInView.xaml",
            ["StatisticsViewModel"] = "Views/StatisticsView.xaml",
            ["TestCatalogueViewModel"] = "Views/TestCatalogueView.xaml",
            ["WorkSheetViewModel"] = "Views/WorkSheetView.xaml",
            ["WorkSheetViewModel"] = "Views/WorkSheetView.xaml",
            ["DerivationPanelViewModel"] = "Views/Panels/DerivationPanelView.xaml",
            ["MethodSheetPanelViewModel"] = "Views/Panels/MethodSheetPanelView.xaml",
        };

    /// <summary>
    /// The commands that are deliberately not bound to a control.
    /// </summary>
    /// <remarks>
    /// Every entry names the view model and the command, and says why the
    /// command is internal. The list is reviewed and explicit: an entry is
    /// removed as soon as the operation becomes reachable.
    /// </remarks>
    private static readonly string[] ReviewedInternalHelpers = Array.Empty<string>();

    private static readonly Regex RelayCommand = new(
        @"\[RelayCommand\]\s*(?:\[[^\]]*\]\s*)*(?:public|private|protected|internal)\s+(?:static\s+)?(?:async\s+)?(?:partial\s+)?[\w<>?\[\]\,\.]+\s+(?<name>\w+)\s*(?:\(|=>|\{)",
        RegexOptions.Compiled);

    [Fact]
    public void Every_command_of_a_view_model_is_bound_in_the_view_that_hosts_it()
    {
        var failures = new List<string>();

        foreach (var (viewModel, host) in HostViews)
        {
            var source = ReadViewModel(viewModel);

            var hostPath = Path.Combine("src", "RefLab.Presentation", host.Replace('/', Path.DirectorySeparatorChar));

            Assert.True(File.Exists(Path.Combine(RepositorySource.Root, hostPath)), "The host view of " + viewModel + " was not found.");

            var hostSource = File.ReadAllText(Path.Combine(RepositorySource.Root, hostPath));

            foreach (var command in Commands(source))
            {
                if (ReviewedInternalHelpers.Contains(viewModel + "." + command, StringComparer.Ordinal))
                {
                    continue;
                }

                if (!IsBound(hostSource, command))
                {
                    failures.Add(viewModel + "." + command);
                }
            }
        }

        Assert.True(
            failures.Count == 0,
            "These commands are not bound in the view that hosts them: " + string.Join(", ", failures));
    }

    [Fact]
    public void Every_view_model_of_the_presentation_layer_is_paired_with_its_view()
    {
        var files = RepositorySource.Files(
            Path.Combine("src", "RefLab.Presentation", "ViewModels"),
            ".cs");

        var declared = files
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Where(name => name.EndsWith("ViewModel", StringComparison.Ordinal))
            .ToArray();

        var unmapped = declared
            .Where(name => !HostViews.ContainsKey(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.True(
            unmapped.Length == 0,
            "These view models are not paired with the view that hosts them: " + string.Join(", ", unmapped));
    }

    [Fact]
    public void The_reviewed_internal_helper_list_is_still_needed()
    {
        var failures = new List<string>();

        foreach (var entry in ReviewedInternalHelpers)
        {
            var separator = entry.IndexOf('.', StringComparison.Ordinal);

            if (separator <= 0)
            {
                failures.Add(entry + " (the entry does not name a view model and a command)");
                continue;
            }

            var viewModel = entry[..separator];
            var command = entry[(separator + 1)..];

            if (!HostViews.TryGetValue(viewModel, out var host))
            {
                failures.Add(entry + " (there is no such view model)");
                continue;
            }

            var source = ReadViewModel(viewModel);

            if (!Commands(source).Contains(command, StringComparer.Ordinal))
            {
                failures.Add(entry + " (there is no such command)");
            }
        }

        Assert.True(
            failures.Count == 0,
            "These entries of the reviewed internal-helper list are no longer needed: " + string.Join(", ", failures));
    }

    private static string ReadViewModel(string viewModel)
    {
        var path = Path.Combine(
            RepositorySource.Root,
            "src",
            "RefLab.Presentation",
            "ViewModels",
            viewModel + ".cs");

        if (!File.Exists(path))
        {
            path = Path.Combine(
                RepositorySource.Root,
                "src",
                "RefLab.Presentation",
                "ViewModels",
                "Panels",
                viewModel + ".cs");
        }

        Assert.True(File.Exists(path), "The view model " + viewModel + " was not found.");

        return File.ReadAllText(path);
    }

    private static IReadOnlyList<string> Commands(string source)
    {
        var names = new List<string>();

        foreach (Match match in RelayCommand.Matches(source))
        {
            var method = match.Groups["name"].Value;

            var property = method.EndsWith("Async", StringComparison.Ordinal)
                ? method[..^"Async".Length]
                : method;

            names.Add(property + "Command");
        }

        return names.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static bool IsBound(string hostSource, string command)
    {
        var pattern = "Command\\s*=\\s*\"\\{Binding\\s+" + Regex.Escape(command) + "\\b";

        return Regex.IsMatch(hostSource, pattern, RegexOptions.Singleline);
    }
}
