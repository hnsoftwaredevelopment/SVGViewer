namespace SVGViewer.Services;

/// <summary>
/// Opens the "export SVG(s) to a XAML resource dictionary" dialog. Abstracted (like
/// <see cref="IRenameDialog"/>/<see cref="INewFolderDialog"/>) so <c>MainViewModel</c> can
/// be unit-tested without popping a real window.
/// </summary>
public interface IExportDialogService
{
    /// <summary>Exports an explicit set of SVG files - one or several, already selected by the user.</summary>
    void ShowForFiles(IReadOnlyList<string> svgFilePaths);

    /// <summary>Exports every SVG file found in a folder (optionally including subfolders).</summary>
    void ShowForFolder(string folderPath);

    /// <summary>Opens the preview window (colour/monochrome + SVG/XAML) for one file.</summary>
    void ShowPreview(string svgFilePath);
}
