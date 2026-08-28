using System.IO;
using System.Windows;
using SVGViewer.ViewModels;
using SVGViewer.Views;

namespace SVGViewer.Services;

/// <summary>Default <see cref="IExportDialogService"/>: builds the view models and shows the real windows.</summary>
public sealed class ExportDialogService : IExportDialogService
{
    public void ShowForFiles(IReadOnlyList<string> svgFilePaths)
    {
        if (svgFilePaths.Count == 0)
        {
            return;
        }

        Show(new ExportToXamlWindow(ExportToXamlViewModel.ForFiles(svgFilePaths)));
    }

    public void ShowForFolder(string folderPath)
    {
        if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
        {
            return;
        }

        Show(new ExportToXamlWindow(ExportToXamlViewModel.ForFolder(folderPath)));
    }

    public void ShowPreview(string svgFilePath)
    {
        if (string.IsNullOrWhiteSpace(svgFilePath) || !File.Exists(svgFilePath))
        {
            return;
        }

        Show(new ConversionPreviewWindow(new ConversionPreviewViewModel(svgFilePath)));
    }

    private static void Show(Window window)
    {
        // Only a window that is actually shown can be an owner (setting a not-yet-shown
        // or closed window throws), so guard with IsLoaded.
        if (Application.Current?.MainWindow is { IsLoaded: true } owner && !ReferenceEquals(owner, window))
        {
            window.Owner = owner;
        }

        window.ShowDialog();
    }
}
