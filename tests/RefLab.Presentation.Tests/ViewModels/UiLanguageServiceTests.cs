using RefLab.Presentation.Common;

namespace RefLab.Presentation.Tests.ViewModels;

/// <summary>
/// The language of the interface.
/// </summary>
/// <remarks>
/// <para>
/// The service owns the language of the workstation. It swaps the language
/// dictionary of the application, and it says that the language has changed
/// so that a view model can react.
/// </para>
/// <para>
/// The tests below run on the laboratory's own machine: they need the WPF
/// application object, which the build agent does not have.
/// </para>
/// </remarks>
public sealed class UiLanguageServiceTests
{
    [Fact]
    public void The_interface_starts_in_english()
    {
        var service = new UiLanguageService(new UiCultureService());

        Assert.Equal(UiLanguage.English, service.Current);
    }

    [Fact]
    public void Choosing_a_language_says_that_the_language_has_changed()
    {
        var service = new UiLanguageService(new UiCultureService());

        var raised = 0;

        service.LanguageChanged += (_, _) => raised++;

        service.SetLanguage(UiLanguage.Arabic);

        Assert.Equal(UiLanguage.Arabic, service.Current);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void Choosing_the_language_that_is_already_shown_changes_nothing()
    {
        var service = new UiLanguageService(new UiCultureService());

        var raised = 0;

        service.LanguageChanged += (_, _) => raised++;

        service.SetLanguage(UiLanguage.English);

        Assert.Equal(0, raised);
    }
}
