namespace SVGViewer.Services;

public class SvgConversionOptions
{
    public SvgOutputFormat Format { get; set; } = SvgOutputFormat.DrawingImage;

    /// <summary>
    /// When true, every generated Geometry gets two extra invisible points (0,0) and
    /// (viewBoxWidth, viewBoxHeight) so its Bounds always spans the icon's full declared
    /// canvas - even if the actual drawn shape doesn't reach the edges. This keeps icons
    /// visually consistent in size when several of them are shown together (e.g. in a
    /// Viewbox or a toolbar), at the cost of a couple of extra "M x,y z" segments at the
    /// start of the path data.
    /// </summary>
    public bool PreserveCanvasSize { get; set; } = true;

    /// <summary>
    /// Only relevant for directory (batch) conversion: recurse into subfolders too.
    /// </summary>
    public bool IncludeSubfolders { get; set; }
}
