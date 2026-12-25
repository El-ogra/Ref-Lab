using System.Globalization;
using System.Runtime.CompilerServices;
using RefLab.Presentation.Tests.Fakes;

namespace RefLab.Presentation.Tests;

/// <summary>
/// Fixes the language of the workstation for the whole test host.
/// </summary>
/// <remarks>
/// <para>
/// The culture of the workstation is fixed to English, so that the comparisons
/// and the formatting of the tests do not depend on the machine the suite runs
/// on. The machine the suite runs on is Arabic, and the culture it inherits
/// made the tests of the suite depend on the locale of the workstation.
/// </para>
/// <para>
/// The dictionary of the English messages is installed before the first test
/// runs, so that a test class that expects the English text finds it even when
/// no other class has installed a dictionary yet.
/// </para>
/// </remarks>
internal static class GlobalCulture
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var en = CultureInfo.GetCultureInfo("en-US");

        CultureInfo.DefaultThreadCurrentCulture = en;
        CultureInfo.DefaultThreadCurrentUICulture = en;

        try
        {
            TestDictionary.Register();
        }
        catch
        {
            // The dictionaries of the repository could not be read at this
            // point. The test classes that need them register them
            // themselves, so the suite is not affected.
        }
    }
}