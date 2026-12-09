using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The operator administration screen: the permission list that is shown, the
/// set that is submitted, and the two password operations.
/// </summary>
/// <remarks>
/// <para>
/// The view model of the screen lives in a project that targets Windows, so
/// the behaviour of the screen is verified by the presentation test project,
/// which runs on the laboratory's own machine. These checks are static, and
/// they run on the build agent, where the Windows desktop runtime is absent.
/// They pin the wiring that the behaviour depends on: that the ticks the
/// administrator sees are the ticks that are read, and that the two password
/// operations are two different commands.
/// </para>
/// </remarks>
public sealed class OperatorAdministrationContractTests
{
    [Fact]
    public void The_permission_list_of_the_view_is_the_list_the_view_model_reads()
    {
        var view = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "Views", "OperatorAdministrationView.xaml"));

        Assert.Contains(
            "ItemsSource=\"{Binding PermissionChoices}\"",
            view,
            StringComparison.Ordinal);

        Assert.Contains(
            "IsChecked=\"{Binding IsSelected, Mode=TwoWay}\"",
            view,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_view_model_submits_the_permissions_that_are_displayed()
    {
        var viewModel = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "ViewModels", "OperatorAdministrationViewModel.cs"));

        // The submitted set is read from the items whose state the view shows.
        Assert.Contains(
            "public IReadOnlyList<string> GrantedPermissions => PermissionChoices",
            viewModel,
            StringComparison.Ordinal);

        Assert.Contains(
            ".Where(choice => choice.IsSelected)",
            viewModel,
            StringComparison.Ordinal);

        // The command receives that set and nothing else.
        Assert.Contains(
            "var granted = GrantedPermissions;",
            viewModel,
            StringComparison.Ordinal);

        Assert.Matches(
            new Regex(
                "AssignOperatorPermissionsCommand\\(\\s*operatorId,\\s*granted\\)",
                RegexOptions.Singleline),
            viewModel);
    }

    [Fact]
    public void An_empty_selection_is_refused_on_the_screen_and_in_the_application_layer()
    {
        var viewModel = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "ViewModels", "OperatorAdministrationViewModel.cs"));

        Assert.Contains(
            "if (granted.Count == 0)",
            viewModel,
            StringComparison.Ordinal);

        var handler = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Application", "Features", "Identity", "AssignOperatorPermissions.cs"));

        Assert.Contains(
            "if (requested.Count == 0 && !request.ConfirmClearAll)",
            handler,
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_two_password_operations_are_two_different_commands()
    {
        var viewModel = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "ViewModels", "OperatorAdministrationViewModel.cs"));

        Assert.Contains(
            "new ChangeOwnPasswordCommand(",
            viewModel,
            StringComparison.Ordinal);

        Assert.Contains(
            "new ResetOperatorPasswordCommand(",
            viewModel,
            StringComparison.Ordinal);

        // The self-service operation names no operator at all: its command
        // record takes the current password and the new one, and nothing
        // else.
        var selfService = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Application", "Features", "Identity", "ChangeOwnPassword.cs"));

        var declaration = CommandDeclaration(selfService, "ChangeOwnPasswordCommand");

        Assert.Contains("CurrentPassword", declaration, StringComparison.Ordinal);
        Assert.Contains("NewPassword", declaration, StringComparison.Ordinal);
        Assert.DoesNotContain("Operator", declaration, StringComparison.OrdinalIgnoreCase);

        // The administrative reset names the operator it resets.
        var administrative = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Application", "Features", "Identity", "ResetOperatorPassword.cs"));

        Assert.Contains(
            "OperatorId",
            CommandDeclaration(administrative, "ResetOperatorPasswordCommand"),
            StringComparison.Ordinal);
    }

    [Fact]
    public void The_session_ends_with_the_history_of_the_visited_screens()
    {
        var shell = ReadRepositoryFile(Path.Combine(
            "src", "RefLab.Presentation", "ViewModels", "ShellViewModel.cs"));

        Assert.Contains("_navigation.ClearHistory();", shell, StringComparison.Ordinal);
        Assert.Contains("_session.Clear();", shell, StringComparison.Ordinal);
    }

    /// <summary>
    /// Reads the declaration of a command record, with its parameter list.
    /// </summary>
    private static string CommandDeclaration(string source, string commandName)
    {
        var match = Regex.Match(
            source,
            "public sealed record " + commandName + "\\((?<body>[^)]*)\\)",
            RegexOptions.Singleline);

        Assert.True(match.Success, "The declaration of " + commandName + " was not found.");

        return match.Value;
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
