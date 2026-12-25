using System.Text.RegularExpressions;

namespace RefLab.Integration.Tests.Presentation;

/// <summary>
/// The screen-level permission gate of finding F-44.
/// </summary>
/// <remarks>
/// <para>
/// The Application layer refuses an operation an operator is not entitled to,
/// but until this gate existed every screen of the laboratory was visible and
/// navigable to every signed-in operator: the refusal arrived after the click
/// as a generic error, and the screen itself disclosed which patient data the
/// laboratory holds.
/// </para>
/// <para>
/// <b>The gate is derived from the code, not chosen.</b> The permissions a
/// screen requires are the permissions of the permission-bearing requests the
/// screen's own view model sends. The checks below re-derive that set from
/// the source of the repository — the view models of the presentation layer
/// and the permission of every request of the Application layer — and fail
/// when the table of the gate and the code disagree. The gate therefore
/// cannot drift away from the requests it describes.
/// </para>
/// <para>
/// The checks are static and run on the build agent, where the Windows desktop
/// runtime is absent. The behaviour of the gate itself is covered by the
/// presentation test project.
/// </para>
/// </remarks>
public sealed class ScreenPermissionContractTests
{
    private const string Presentation = "src/RefLab.Presentation";

    private const string Application = "src/RefLab.Application";

    [Fact]
    public void The_gate_agrees_with_the_requests_each_screen_sends()
    {
        var derived = DerivedPermissionsOfEveryScreen();

        var declared = DeclaredPermissionsOfEveryScreen();

        var failures = new List<string>();

        foreach (var screen in derived.Keys)
        {
            // A screen whose own requests carry no permission is not gated,
            // and the registry therefore declares nothing for it.
            var expected = derived[screen].OrderBy(name => name, StringComparer.Ordinal).ToArray();

            var actual = declared.TryGetValue(screen, out var declaredPermissions)
                ? declaredPermissions.OrderBy(name => name, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();

            if (!expected.SequenceEqual(actual, StringComparer.Ordinal))
            {
                failures.Add(
                    screen + ": the gate declares [" + string.Join(", ", actual) +
                    "] and the requests of the screen require [" + string.Join(", ", expected) + "].");
            }
        }

        foreach (var screen in declared.Keys)
        {
            if (!derived.ContainsKey(screen))
            {
                failures.Add(screen + ": the gate declares a screen that the navigation table does not carry.");
            }
        }

        Assert.True(
            failures.Count == 0,
            "The screen-level permission gate does not agree with the requests of the screens:" +
            Environment.NewLine +
            string.Join(Environment.NewLine, failures));
    }

    /// <summary>
    /// Every screen whose own requests carry no permission stays open.
    /// </summary>
    /// <remarks>
    /// There is nothing to refuse on a screen that asks for nothing that is
    /// permission-bearing, so such a screen is never gated. The general
    /// patient search is one of them, and that is the deliberate exception
    /// recorded in the Phase 1 completion record.
    /// </remarks>
    [Fact]
    public void A_screen_whose_own_requests_carry_no_permission_is_not_gated()
    {
        var derived = DerivedPermissionsOfEveryScreen();

        foreach (var screen in new[] { "Audit", "About", "TestCatalogue", "SignIn" })
        {
            Assert.True(
                derived.ContainsKey(screen),
                "The screen " + screen + " is not registered, so the check cannot be made.");

            Assert.Empty(derived[screen]);
        }
    }

    /// <summary>
    /// The general patient search stays open and the follow-up register does not.
    /// </summary>
    [Fact]
    public void The_general_patient_search_is_open_and_the_follow_up_register_is_not()
    {
        var permissions = PermissionsOfTheRequests();

        // The general patient search carries no permission, so it never
        // appears in the gate and it stays open to any signed-in operator.
        Assert.False(permissions.ContainsKey("SearchPatientsQuery"));

        // The follow-up register requires the permission of the search.
        Assert.True(permissions.ContainsKey("FollowUpCaseQuery"));
        Assert.Equal("SearchPatients", permissions["FollowUpCaseQuery"]);

        // The reception desk is gated by the follow-up register it carries.
        var derived = DerivedPermissionsOfEveryScreen();

        Assert.Equal(new[] { "SearchPatients" }, derived["Reception"]);
    }

    /// <summary>
    /// Every permission of the product is enforced by at least one request.
    /// </summary>
    /// <remarks>
    /// The gate is only as good as the permission model underneath it. A
    /// permission that no request enforces would leave a screen that nothing
    /// can refuse, and the administrator would be offered a control that does
    /// nothing.
    /// </remarks>
    [Fact]
    public void Every_declared_permission_is_enforced_by_at_least_one_request()
    {
        var declared = Enum.GetNames<Domain.Identity.Permission>();

        var enforced = PermissionsOfTheRequests().Values.Distinct(StringComparer.Ordinal).ToArray();

        var missing = declared.Except(enforced, StringComparer.Ordinal).ToArray();

        Assert.True(
            missing.Length == 0,
            "These permissions are declared and enforced by no request: " + string.Join(", ", missing));
    }

    /// <summary>
    /// The refusal of the gate is a message of the interface, in both
    /// languages.
    /// </summary>
    [Fact]
    public void The_refusal_of_the_gate_is_carried_by_both_dictionaries()
    {
        var english = ReadDictionary("Strings.xaml");
        var arabic = ReadDictionary("Strings.ar.xaml");

        foreach (var key in new[] { "Msg.ScreenNotPermitted", "Msg.ScreenNotPermittedSeveral" })
        {
            Assert.True(english.ContainsKey(key), "The English dictionary does not carry " + key + ".");
            Assert.True(arabic.ContainsKey(key), "The Arabic dictionary does not carry " + key + ".");

            Assert.Contains("{0}", english[key], StringComparison.Ordinal);
            Assert.Contains("{0}", arabic[key], StringComparison.Ordinal);
        }

        // The name of every permission is a message of the interface too, so
        // that the refusal names the permission in the language of the
        // operator.
        foreach (var permission in Enum.GetNames<Domain.Identity.Permission>())
        {
            var key = "Permission." + permission;

            Assert.True(english.ContainsKey(key), "The English dictionary does not carry " + key + ".");
            Assert.True(arabic.ContainsKey(key), "The Arabic dictionary does not carry " + key + ".");
        }
    }

    /// <summary>
    /// The navigation service consults the gate before it opens a screen.
    /// </summary>
    [Fact]
    public void The_navigation_service_consults_the_gate_before_it_opens_a_screen()
    {
        var navigation = ReadFile(Path.Combine(Presentation, "Navigation", "NavigationService.cs"));

        Assert.Contains("ScreenPermissionGate", navigation, StringComparison.Ordinal);
        Assert.Contains("_permissions.CanOpen(screenKey)", navigation, StringComparison.Ordinal);
        Assert.Contains("LastRefusal", navigation, StringComparison.Ordinal);

        // The gate is consulted before the view is located, so that a screen
        // the operator may not use is never even created.
        var gate = navigation.IndexOf("_permissions.CanOpen(screenKey)", StringComparison.Ordinal);
        var locate = navigation.IndexOf("_viewLocator.Locate(screenKey)", StringComparison.Ordinal);

        Assert.True(gate > 0 && locate > 0 && gate < locate, "The gate is not consulted before the view is located.");
    }

    /// <summary>
    /// The permissions of every request of the Application layer that carries
    /// one.
    /// </summary>
    /// <returns>The permission of every permission-bearing request, by the name of the request.</returns>
    private static Dictionary<string, string> PermissionsOfTheRequests()
    {
        var permissions = new Dictionary<string, string>(StringComparer.Ordinal);

        // The declaration of a type: it starts a line, it carries a
        // visibility, and it names the type. The pattern does not match the
        // prose of the documentation comments.
        var declaration = new Regex(
            @"^[ \t]*(?:public|internal|protected|private)[ \t]+(?:sealed[ \t]+)?(?:partial[ \t]+)?(?:record|class)[ \t]+(?<name>[A-Za-z0-9_]+)",
            RegexOptions.Multiline | RegexOptions.Compiled);

        var marker = new Regex(
            @"Permission\s+Permission\s*=>\s*Permission\.(?<name>[A-Za-z0-9_]+)",
            RegexOptions.Compiled);

        foreach (var file in SourceFiles(Application, ".cs"))
        {
            var source = File.ReadAllText(file);

            var declarations = declaration.Matches(source).ToArray();

            foreach (Match requirement in Regex.Matches(source, @"IRequirePermission"))
            {
                // The type that carries the requirement is the last one that
                // was declared before it.
                var owner = declarations.LastOrDefault(match => match.Index < requirement.Index);

                if (owner is null)
                {
                    continue;
                }

                var name = owner.Groups["name"].Value;

                if (permissions.ContainsKey(name))
                {
                    continue;
                }

                var tail = source[requirement.Index..Math.Min(source.Length, requirement.Index + 1200)];

                var permission = marker.Match(tail);

                if (permission.Success)
                {
                    permissions[name] = permission.Groups["name"].Value;
                }
            }
        }

        return permissions;
    }

    /// <summary>
    /// The permissions the requests of every screen require, derived from the
    /// source.
    /// </summary>
    /// <returns>The permissions of every registered screen, by the key of the screen.</returns>
    private static Dictionary<string, List<string>> DerivedPermissionsOfEveryScreen()
    {
        var permissions = PermissionsOfTheRequests();

        var derived = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (var (screen, view) in RegisteredScreens())
        {
            var required = new HashSet<string>(StringComparer.Ordinal);

            foreach (var viewModel in ViewModelsOf(view))
            {
                foreach (var request in RequestsSentBy(viewModel))
                {
                    if (permissions.TryGetValue(request, out var permission))
                    {
                        required.Add(permission);
                    }
                }
            }

            derived[screen] = required.OrderBy(name => name, StringComparer.Ordinal).ToList();
        }

        return derived;
    }

    /// <summary>
    /// The permissions the gate declares for every screen, read from the
    /// source of the registry.
    /// </summary>
    /// <returns>The permissions of every gated screen, by the key of the screen.</returns>
    private static Dictionary<string, List<string>> DeclaredPermissionsOfEveryScreen()
    {
        var source = ReadFile(Path.Combine(Presentation, "Navigation", "ScreenPermissionRegistry.cs"));

        var declared = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        foreach (Match entry in Regex.Matches(
                     source,
                     @"\[ScreenKeys\.(?<screen>[A-Za-z0-9_]+)\]\s*=\s*new\[\]\s*\{(?<body>[^}]*)\}",
                     RegexOptions.Singleline))
        {
            var permissions = Regex.Matches(entry.Groups["body"].Value, @"Permission\.(?<name>[A-Za-z0-9_]+)")
                .Select(match => match.Groups["name"].Value)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToList();

            declared[entry.Groups["screen"].Value] = permissions;
        }

        return declared;
    }

    /// <summary>
    /// The registered screens and the view of each of them.
    /// </summary>
    private static IEnumerable<(string Screen, string View)> RegisteredScreens()
    {
        var source = ReadFile(Path.Combine(Presentation, "Navigation", "ScreenRegistry.cs"));

        foreach (Match entry in Regex.Matches(
                     source,
                     @"\[ScreenKeys\.(?<screen>[A-Za-z0-9_]+)\]\s*=\s*typeof\(Views\.(?<view>[A-Za-z0-9_]+)\)"))
        {
            yield return (entry.Groups["screen"].Value, entry.Groups["view"].Value);
        }
    }

    /// <summary>
    /// The view models of a screen: its own, and the ones of the panels it
    /// hosts.
    /// </summary>
    private static IEnumerable<string> ViewModelsOf(string view)
    {
        var own = ViewModelOf(view);

        if (own is not null)
        {
            yield return own;
        }

        var markup = ReadFileOrNull(FindFile(Path.Combine(Presentation, "Views"), view + ".xaml"));

        if (markup is null)
        {
            yield break;
        }

        foreach (Match element in Regex.Matches(markup, @"<[A-Za-z0-9_]+:(?<name>[A-Za-z0-9_]+View)\b"))
        {
            var hosted = element.Groups["name"].Value;

            if (string.Equals(hosted, view, StringComparison.Ordinal))
            {
                continue;
            }

            var codeBehind = FindFile(Path.Combine(Presentation, "Views"), hosted + ".xaml.cs");

            if (codeBehind is null)
            {
                continue;
            }

            var hostedModel = ViewModelOf(hosted);

            if (hostedModel is not null)
            {
                yield return hostedModel;
            }
        }
    }

    /// <summary>
    /// The view model a view receives, by the constructor of the view.
    /// </summary>
    private static string? ViewModelOf(string view)
    {
        var codeBehind = FindFile(Path.Combine(Presentation, "Views"), view + ".xaml.cs");

        if (codeBehind is null)
        {
            return null;
        }

        var source = File.ReadAllText(codeBehind);

        var constructor = Regex.Match(
            source,
            @"public\s+" + Regex.Escape(view) + @"\s*\(\s*(?<viewmodel>[A-Za-z0-9_]*ViewModel)\s+[A-Za-z0-9_]+\s*\)");

        return constructor.Success ? constructor.Groups["viewmodel"].Value : null;
    }

    /// <summary>
    /// The requests a view model sends.
    /// </summary>
    private static IEnumerable<string> RequestsSentBy(string viewModel)
    {
        var file = FindFile(Path.Combine(Presentation, "ViewModels"), viewModel + ".cs");

        if (file is null)
        {
            yield break;
        }

        var source = File.ReadAllText(file);

        foreach (Match request in Regex.Matches(source, @"new\s+(?<name>[A-Za-z0-9_]+)\s*\("))
        {
            yield return request.Groups["name"].Value;
        }
    }

    private static IEnumerable<string> SourceFiles(string relativeDirectory, string extension)
    {
        var directory = Path.Combine(RepositoryRoot(), relativeDirectory);

        foreach (var path in Directory.EnumerateFiles(directory, "*" + extension, SearchOption.AllDirectories))
        {
            if (path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                continue;
            }

            yield return path;
        }
    }

    private static string? FindFile(string relativeDirectory, string fileName)
    {
        var directory = Path.Combine(RepositoryRoot(), relativeDirectory);

        if (!Directory.Exists(directory))
        {
            return null;
        }

        return Directory
            .EnumerateFiles(directory, fileName, SearchOption.AllDirectories)
            .FirstOrDefault(path =>
                !path.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
                !path.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
    }

    private static string? ReadFileOrNull(string? path) =>
        path is null ? null : File.ReadAllText(path);

    private static string ReadFile(string relativePath) =>
        File.ReadAllText(Path.Combine(RepositoryRoot(), relativePath));

    private static Dictionary<string, string> ReadDictionary(string fileName)
    {
        var document = System.Xml.Linq.XDocument.Load(
            Path.Combine(RepositoryRoot(), Presentation, "Resources", fileName));

        var messages = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var element in document.Root?.Elements() ?? Enumerable.Empty<System.Xml.Linq.XElement>())
        {
            var key = element
                .Attribute(System.Xml.Linq.XNamespace.Get("http://schemas.microsoft.com/winfx/2006/xaml") + "Key")
                ?.Value;

            if (key is not null)
            {
                messages[key] = element.Value;
            }
        }

        return messages;
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "RefLab.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            "The repository root was not found: no RefLab.sln above " + AppContext.BaseDirectory + ".");
    }
}
