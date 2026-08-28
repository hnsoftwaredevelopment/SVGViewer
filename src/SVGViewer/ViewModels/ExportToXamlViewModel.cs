using System.Collections.ObjectModel;
using System.IO;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Win32;

using SVGViewer.Localization;
using SVGViewer.Services;

namespace SVGViewer.ViewModels;

/// <summary>
/// Backs the "export to XAML resource" dialog opened from SVGViewer's context menus
/// (one SVG, several selected SVGs, or a whole folder). Reuses the same conversion
/// engine (<see cref="SvgConverterLogic"/>) originally built for the standalone
/// SvgResourceConverter app, so both tools always convert SVGs identically.
/// </summary>
public partial class ExportToXamlViewModel : ObservableObject
{
    private readonly IReadOnlyList<string>? _explicitFiles;
    private readonly string? _folderPath;
    private readonly FileOpenService _fileOpenService = new();

    private ExportToXamlViewModel ( IReadOnlyList<string>? explicitFiles, string? folderPath )
    {
        _explicitFiles = explicitFiles;
        _folderPath = folderPath;
        IsFolderMode = folderPath is not null;

        FormatChoices = new ObservableCollection<LocalizedChoice<SvgOutputFormat>>
                {
                new(SvgOutputFormat.DrawingImage, "ExportFormatDrawingImage"),
                new(SvgOutputFormat.Geometry, "ExportFormatGeometry"),
                new(SvgOutputFormat.DrawingBrush, "ExportFormatDrawingBrush"),
                };
        _selectedFormat = FormatChoices [ 0 ];

        Results = new ObservableCollection<ExportResultRow> ();
        OutputPath = SuggestOutputPath ();
        _statusMessage = Loc.Get ( "ExportStatusReady" );
    }

    /// <summary>Exports an explicit, already-known set of SVG files (single or multi-select).</summary>
    public static ExportToXamlViewModel ForFiles ( IReadOnlyList<string> files ) => new ( files, null );

    /// <summary>Exports every SVG found in a folder - the file list is (re)resolved when <see cref="IncludeSubfolders"/> changes.</summary>
    public static ExportToXamlViewModel ForFolder ( string folder ) => new ( null, folder );

    public bool IsFolderMode { get; }

    /// <summary>Short summary shown at the top of the dialog, e.g. "3 SVG file(s) selected".</summary>
    public string SourceSummary => IsFolderMode
                                        ? Loc.Format ( "ExportSourceFolderFormat", ResolveSourcePaths ().Count, _folderPath )
                                        : Loc.Format ( "ExportSourceFilesFormat", _explicitFiles!.Count );

    public ObservableCollection<LocalizedChoice<SvgOutputFormat>> FormatChoices { get; }

    public ObservableCollection<ExportResultRow> Results { get; }

    [ObservableProperty]
    private LocalizedChoice<SvgOutputFormat> _selectedFormat = null!;

    [ObservableProperty]
    private bool _preserveCanvasSize = true;

    [ObservableProperty]
    private bool _includeSubfolders;

    [ObservableProperty]
    private string _outputPath = string.Empty;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _lastExportSucceeded;

    partial void OnIncludeSubfoldersChanged ( bool value )
    {
        // Only meaningful in folder mode, where toggling this re-scans the folder -
        // refresh the "N files found" summary so the user sees the effect immediately.
        if ( IsFolderMode )
        {
            OnPropertyChanged ( nameof ( SourceSummary ) );
        }
    }

    [RelayCommand]
    private void BrowseOutput ()
    {
        var dialog = new SaveFileDialog
        {
            Title = Loc.Get("ExportBrowseTitle"),
            Filter = "XAML (*.xaml)|*.xaml",
            DefaultExt = ".xaml",
            FileName = Path.GetFileName(OutputPath),
        };
        var directory = Path.GetDirectoryName(OutputPath);
        if ( !string.IsNullOrEmpty ( directory ) && Directory.Exists ( directory ) )
        {
            dialog.InitialDirectory = directory;
        }

        if ( dialog.ShowDialog () == true )
        {
            OutputPath = dialog.FileName;
        }
    }

    [RelayCommand ( CanExecute = nameof ( CanExport ) )]
    private async Task Export ()
    {
        var sourcePaths = ResolveSourcePaths();
        if ( sourcePaths.Count == 0 )
        {
            StatusMessage = Loc.Get ( "ExportStatusNoFilesFound" );
            return;
        }

        if ( string.IsNullOrWhiteSpace ( OutputPath ) )
        {
            StatusMessage = Loc.Get ( "ExportStatusSelectOutputFirst" );
            return;
        }

        IsBusy = true;
        ExportCommand.NotifyCanExecuteChanged ();
        try
        {
            var options = new SvgConversionOptions
            {
                Format = SelectedFormat.Value,
                PreserveCanvasSize = PreserveCanvasSize,
            };

            var results = await Task.Run(() => sourcePaths.Select(f => SvgConverterLogic.ConvertFile(f, options)).ToList());

            Results.Clear ();
            var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var accepted = new List<SvgIconResult>();
            var okCount = 0;

            foreach ( var result in results )
            {
                var fileName = Path.GetFileName(result.FilePath);
                if ( !result.Succeeded )
                {
                    Results.Add ( new ExportResultRow ( fileName, result.Key, Loc.Format ( "ExportErrorConversionFailedFormat", result.Error ), isError: true ) );
                    continue;
                }

                if ( !usedKeys.Add ( result.Key ) )
                {
                    Results.Add ( new ExportResultRow ( fileName, result.Key, Loc.Format ( "ExportStatusDuplicateKeyFormat", result.Key ), isError: true ) );
                    continue;
                }

                accepted.Add ( result );
                okCount++;
                Results.Add ( new ExportResultRow ( fileName, result.Key, Loc.Get ( "ExportStatusOk" ), isError: false ) );
            }

            if ( okCount > 0 )
            {
                var document = SvgConverterLogic.BuildResourceDictionary(accepted);
                var directory = Path.GetDirectoryName(OutputPath);
                if ( !string.IsNullOrEmpty ( directory ) )
                {
                    Directory.CreateDirectory ( directory );
                }

                document.Save ( OutputPath );
                LastExportSucceeded = true;
                StatusMessage = Loc.Format ( "ExportStatusSuccessFormat", okCount, OutputPath );
            }
            else
            {
                LastExportSucceeded = false;
                StatusMessage = Loc.Get ( "ExportStatusNoFilesFound" );
            }
        }
        catch ( Exception ex )
        {
            Logger.Error ( "Export to XAML failed.", ex );
            LastExportSucceeded = false;
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
            ExportCommand.NotifyCanExecuteChanged ();
            OpenOutputFolderCommand.NotifyCanExecuteChanged ();
        }
    }

    private bool CanExport () => !IsBusy;

    [RelayCommand ( CanExecute = nameof ( CanOpenOutputFolder ) )]
    private void OpenOutputFolder () => _fileOpenService.ShowInExplorer ( OutputPath );

    private bool CanOpenOutputFolder () => LastExportSucceeded && File.Exists ( OutputPath );

    /// <summary>The files to convert: the explicit selection, or a fresh scan of the folder.</summary>
    private IReadOnlyList<string> ResolveSourcePaths () =>
            IsFolderMode ? SvgConverterLogic.FindSvgFiles ( _folderPath!, IncludeSubfolders ) : _explicitFiles!;

    private string SuggestOutputPath ()
    {
        if ( IsFolderMode )
        {
            var folderName = new DirectoryInfo(_folderPath!).Name;
            return Path.Combine ( _folderPath!, $"{folderName}.xaml" );
        }

        if ( _explicitFiles!.Count == 1 )
        {
            var only = _explicitFiles[0];
            var dir = Path.GetDirectoryName(only) ?? string.Empty;
            return Path.Combine ( dir, $"{Path.GetFileNameWithoutExtension ( only )}.xaml" );
        }

        var commonDir = Path.GetDirectoryName(_explicitFiles[0]) ?? string.Empty;
        return Path.Combine ( commonDir, "Icons.xaml" );
    }
}
