using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RefLab.Presentation.Bootstrap;
using RefLab.Presentation.Common;

namespace RefLab.Presentation.ViewModels;

/// <summary>
/// The view model of the about screen.
/// </summary>
/// <remarks>
/// <para>
/// The screen tells the operator which build is installed and what it is
/// attached to, and it writes the support information the operator is asked
/// for when the laboratory calls for help.
/// </para>
/// </remarks>
public sealed partial class AboutViewModel : ViewModelBase
{
    private readonly WorkstationDatabase _database;
    private readonly WorkstationPaths _paths;

    /// <summary>Initialises a new view model.</summary>
    /// <param name="executor">The request executor.</param>
    /// <param name="database">The laboratory database the workstation is attached to.</param>
    /// <param name="paths">The paths of the workstation.</param>
    public AboutViewModel(
        RequestExecutor executor,
        WorkstationDatabase database,
        WorkstationPaths paths)
        : base(executor)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }

    /// <inheritdoc />
    public override string Title => "About this build";

    /// <summary>The version of the build that is installed.</summary>
    public string VersionText => SupportInformation.VersionOf();

    /// <summary>The moment the build was produced.</summary>
    public string BuildDateText => SupportInformation.BuildDateOf();

    /// <summary>The laboratory database the workstation is attached to.</summary>
    public string DatabaseText => _database.Name;

    /// <summary>The server the laboratory database is held on.</summary>
    public string ServerText => _database.Server;

    /// <summary>The file the diagnostic log is written to.</summary>
    public string LogPathText => _paths.LogPath;

    /// <summary>The configuration file of the workstation.</summary>
    public string ConfigurationPathText => _paths.ConfigurationPath;

    /// <summary>The file the support information was written to.</summary>
    [ObservableProperty]
    private string? _supportFilePath;

    /// <summary>
    /// Writes the support information of the workstation to a file.
    /// </summary>
    [RelayCommand]
    private void WriteSupportFile()
    {
        var content = SupportInformation.Build(
            _database.Name,
            _database.Server,
            _paths.LogPath,
            _paths.ConfigurationPath);

        var name = "reflab-support-"
                    + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture)
                    + ".txt";

        // The file is written in the documents of the operator, because that
        // is where the operator looks for it. A workstation whose
        // application folder is read-only — the usual case of an installed
        // product — would otherwise refuse to write it.
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        if (string.IsNullOrWhiteSpace(folder))
        {
            folder = AppContext.BaseDirectory;
        }

        var path = Path.Combine(folder, name);

        try
        {
            SupportInformation.Write(path, content);
        }
        catch (Exception exception)
        {
            ErrorMessage = UiText.Format("Msg.SupportInformationFailed", exception.Message);

            return;
        }

        SupportFilePath = path;

        StatusMessage = UiText.Format("Msg.SupportInformationWritten", path);
    }
}
