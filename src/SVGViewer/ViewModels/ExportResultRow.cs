namespace SVGViewer.ViewModels;

/// <summary>One row in the export dialog's result grid: what happened to a single SVG file.</summary>
public sealed class ExportResultRow
{
    public ExportResultRow(string fileName, string key, string status, bool isError)
    {
        FileName = fileName;
        Key = key;
        Status = status;
        IsError = isError;
    }

    public string FileName { get; }
    public string Key { get; }
    public string Status { get; }
    public bool IsError { get; }
}
