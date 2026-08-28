namespace SVGViewer.Services;

/// <summary>
/// The resource shapes the converter can emit for each SVG icon. All are written into the
/// same kind of output: a plain ResourceDictionary XAML file, ready to merge into an
/// App.xaml (or any other) ResourceDictionary.
/// </summary>
public enum SvgOutputFormat
{
    /// <summary>
    /// Geometry (+ DrawingGroup, DrawingImage) resources that keep the SVG's own colors.
    /// Use as the Source of an &lt;Image&gt;.
    /// </summary>
    DrawingImage,

    /// <summary>
    /// A single Geometry that unions all paths into one solid, colorless shape. Use as the
    /// Data of a &lt;Path&gt; together with any Foreground/Fill brush - ideal for icons that
    /// should recolor with the theme.
    /// </summary>
    Geometry,

    /// <summary>
    /// The same colored DrawingGroup as <see cref="DrawingImage"/>, but wrapped as a
    /// DrawingBrush instead of an ImageSource. Use as a Background, Fill or OpacityMask on
    /// any element - not just inside an &lt;Image&gt;.
    /// </summary>
    DrawingBrush,
}
