using System.Windows.Media;
using System.Xml.Linq;

namespace SVGViewer.Services;

/// <summary>
/// The result of converting a single SVG file: either a successfully converted icon
/// (with the XAML fragments ready to be inserted into a ResourceDictionary and a
/// colored preview image), or an error message.
/// </summary>
public class SvgIconResult
{
    public required string FilePath { get; init; }

    public required string Key { get; init; }

    /// <summary>Always rendered in color, regardless of the chosen output format - used only for the on-screen preview list.</summary>
    public ImageSource? Preview { get; init; }

    /// <summary>The top-level XAML elements (Geometry/DrawingGroup/DrawingImage, or Geometry/GeometryGroup) to add to the resulting ResourceDictionary, in the order they should appear.</summary>
    public IReadOnlyList<XElement> XamlEntries { get; init; } = Array.Empty<XElement>();

    public string? Error { get; init; }

    public bool Succeeded => Error is null;
}
