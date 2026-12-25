using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RefLab.Infrastructure.Configuration;
using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Common;

namespace RefLab.Presentation;

/// <summary>
/// The WPF application.
/// </summary>
/// <remarks>
/// <para>
/// ⚠ <b>The namespace <c>RefLab.Application</c> shadows the WPF type
/// <c>System.Windows.Application</c> inside this project.</b> Any unqualified
/// reference to <c>Application</c> in this file would resolve to the namespace
/// and fail to compile with CS0118, which
/// <c>TreatWarningsAsErrors=true</c> turns into a build break. The type is
/// therefore always written in its fully qualified form.
/// </para>
/// <para>
/// The application owns the generic host. The host builds the four layers and
/// the main window is resolved from it, so the window and its view model are
/// created through dependency injection.
/// </para>
/// </remarks>
public partial class App : System.Windows.Application
{
    private IHost? _host;

    /// <inheritdoc />
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // The runtime messages are read from the dictionary of the running
        // application, so that they follow the language the operator chose.
        var application = System.Windows.Application.Current;

        if (application is not null)
        {
            Common.UiText.Use(application.Resources);
        }

        try
        {
            _host = CompositionRoot.BuildHost();
        }
        catch (WorkstationConfigurationException exception)
        {
            // The workstation is not configured well enough to be used. The
            // operator is told what to do about it, rather than being shown
            // the stack trace of an exception they cannot act on.
            // The message of the interface is a key of the dictionaries,
            // so that the operator reads it in the language of the
            // workstation.
            var message = string.IsNullOrEmpty(exception.ResourceKey)
                ? exception.Message
                : UiText.Format(exception.ResourceKey, exception.Arguments.ToArray());

            System.Windows.MessageBox.Show(
                message,
                UiText.Resolve("Msg.ConfigurationInvalid"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            Shutdown(2);

            return;
        }
        catch (Exception exception)
        {
            // A failure the product did not anticipate is reported the same
            // way: the operator is told what happened and the application
            // stops cleanly. An unhandled exception would leave the operator
            // with the Windows crash dialogue and a stack trace, which is
            // neither an instruction nor a support record.
            System.Windows.MessageBox.Show(
                UiText.Format("Msg.UnexpectedStartupFailure", exception.Message),
                UiText.Resolve("Msg.ConfigurationInvalid"),
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(3);

            return;
        }

        var signInWindow = _host.Services.GetRequiredService<SignInWindow>();
        System.Windows.Application.Current.MainWindow = signInWindow;
        signInWindow.Show();
    }

    /// <inheritdoc />
    protected override void OnExit(ExitEventArgs e)
    {
        _host?.Dispose();
        _host = null;

        base.OnExit(e);
    }
}
