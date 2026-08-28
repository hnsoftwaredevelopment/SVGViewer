using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Xml.Linq;
using SharpVectors.Converters;
using SharpVectors.Renderers.Wpf;

namespace SVGViewer.Services;

/// <summary>
/// Core SVG -&gt; XAML conversion engine.
///
/// The actual SVG parsing/rendering is done by SharpVectors (the same engine used by the
/// existing "SvgToXaml" command-line tool at Voortman), which turns an SVG file into a
/// WPF <see cref="DrawingGroup"/>. Everything in this class is post-processing of that
/// DrawingGroup (and of the XAML text SharpVectors writes for it) to produce the compact,
/// hand-written-looking resource shapes used throughout the Voortman WPF applications:
///
///   - DrawingImage mode: a Geometry (or several, numbered) + a DrawingGroup that
///     references them + a DrawingImage that references the DrawingGroup. Only the
///     DrawingImage keeps the plain SVG file name as its key, e.g.:
///       &lt;Geometry x:Key="MailingsGeometry"&gt;F1 M...&lt;/Geometry&gt;
///       &lt;DrawingGroup x:Key="MailingsDrawingGroup" ClipGeometry="..."&gt;
///         &lt;GeometryDrawing Brush="#FF000000" Geometry="{StaticResource MailingsGeometry}" /&gt;
///       &lt;/DrawingGroup&gt;
///       &lt;DrawingImage x:Key="Mailings" Drawing="{StaticResource MailingsDrawingGroup}" /&gt;
///
///   - Geometry mode: a single Geometry, or (when the icon is made up of more than one
///     path) a GeometryGroup with one child Geometry per path - no color information,
///     keyed with the plain SVG file name, e.g.:
///       &lt;GeometryGroup x:Key="NewLibraryIcon"&gt;
///         &lt;Geometry&gt;M4 4h12...&lt;/Geometry&gt;
///         &lt;Geometry&gt;M8 8h6...&lt;/Geometry&gt;
///       &lt;/GeometryGroup&gt;
///
/// Portions of this file (the DrawingGroup post-processing: clip-geometry inlining,
/// collapsing nested groups, folding PathGeometry into a Geometry="F1 ..." attribute,
/// and the canvas-size preserving trick) are adapted from the open-source "SvgToXaml"
/// project by Bernd Klaiber (https://github.com/BerndK/SvgToXaml, BSD-style license) -
/// see THIRD-PARTY-NOTICES.md.
/// </summary>
public static class SvgConverterLogic
{
    internal static readonly XNamespace NsDef = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    internal static readonly XNamespace NsX = "http://schemas.microsoft.com/winfx/2006/xaml";

    public static IReadOnlyList<string> FindSvgFiles(string folder, bool includeSubfolders)
    {
        try
        {
            var option = includeSubfolders ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            return Directory.GetFiles(folder, "*.svg", option)
                .Concat(Directory.GetFiles(folder, "*.svgz", option))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch
        {
            return Array.Empty<string>();
        }
    }

    /// <summary>The resource key the user will use in their app is always exactly the SVG file name (without extension), made safe as a XAML identifier.</summary>
    public static string SanitizeKey(string name)
    {
        var result = Regex.Replace(name, @"[^0-9a-zA-Z_]", "_");
        if (Regex.IsMatch(result, "^[0-9]"))
            result = "_" + result;
        return result;
    }

    public static SvgIconResult ConvertFile(string filePath, SvgConversionOptions options)
    {
        var key = SanitizeKey(Path.GetFileNameWithoutExtension(filePath));
        try
        {
            var drawingGroup = ReadSvgAsDrawingGroup(filePath);

            if (options.PreserveCanvasSize)
                SetSizeToGeometries(drawingGroup);
            RemoveObjectNames(drawingGroup);

            // Always render a colored preview, independent of the chosen output format,
            // purely so the user can visually recognize the icon in the list.
            var previewImage = new DrawingImage(drawingGroup);
            if (previewImage.CanFreeze)
                previewImage.Freeze();

            var xamlUntidy = WpfObjectToXamlString(drawingGroup);
            var doc = XDocument.Parse(xamlUntidy);
            var root = doc.Root ?? throw new InvalidOperationException("SharpVectors did not return a usable drawing.");
            StripNamespaceDeclarations(root); // final declarations are added once, on the combined ResourceDictionary root

            InlineClipping(root);
            RemoveCascadedDrawingGroup(root);
            CollapsePathGeometries(root);

            IReadOnlyList<XElement> entries;
            switch (options.Format)
            {
                case SvgOutputFormat.DrawingImage:
                    entries = BuildDrawingImageEntries(root, key);
                    break;
                case SvgOutputFormat.DrawingBrush:
                    entries = BuildDrawingBrushEntries(root, key);
                    break;
                default: // Geometry
                    var canvasSize = options.PreserveCanvasSize ? GetSizeFromDrawingGroup(drawingGroup) : null;
                    entries = BuildGeometryEntries(BuildUnionGeometry(drawingGroup), key, canvasSize);
                    break;
            }

            return new SvgIconResult { FilePath = filePath, Key = key, Preview = previewImage, XamlEntries = entries };
        }
        catch (Exception ex)
        {
            Logger.Error($"Conversion of '{filePath}' failed.", ex);
            return new SvgIconResult { FilePath = filePath, Key = key, Error = ex.Message };
        }
    }

    /// <summary>Wraps the converted icons into one ResourceDictionary XDocument, skipping any that failed. Assumes duplicate keys have already been resolved by the caller.</summary>
    public static XDocument BuildResourceDictionary(IEnumerable<SvgIconResult> results)
    {
        var root = new XElement(NsDef + "ResourceDictionary",
            new XAttribute(XNamespace.Xmlns + "x", NsX.NamespaceName));
        foreach (var result in results)
        {
            if (!result.Succeeded)
                continue;
            root.Add(result.XamlEntries);
        }
        return new XDocument(new XDeclaration("1.0", "utf-8", null), root);
    }

    private static void StripNamespaceDeclarations(XElement element)
    {
        foreach (var attribute in element.DescendantsAndSelf().SelectMany(e => e.Attributes()).Where(a => a.IsNamespaceDeclaration).ToList())
            attribute.Remove();
    }

    // ----------------------------------------------------------------------------
    // DrawingImage mode
    // ----------------------------------------------------------------------------

    private static IReadOnlyList<XElement> BuildDrawingImageEntries(XElement drawingGroupRoot, string key)
    {
        var geometryElements = ExtractGeometries(drawingGroupRoot, key);

        SetKey(drawingGroupRoot, key + "DrawingGroup");

        var drawingImageElement = new XElement(NsDef + "DrawingImage",
            new XAttribute(NsX + "Key", key),
            new XAttribute("Drawing", $"{{StaticResource {key}DrawingGroup}}"));

        var entries = new List<XElement>(geometryElements.Count + 2);
        entries.AddRange(geometryElements);
        entries.Add(drawingGroupRoot);
        entries.Add(drawingImageElement);
        return entries;
    }

    // ----------------------------------------------------------------------------
    // DrawingBrush mode (same colored DrawingGroup, wrapped as a brush)
    // ----------------------------------------------------------------------------

    private static IReadOnlyList<XElement> BuildDrawingBrushEntries(XElement drawingGroupRoot, string key)
    {
        var geometryElements = ExtractGeometries(drawingGroupRoot, key);

        SetKey(drawingGroupRoot, key + "DrawingGroup");

        // Uniform so the icon keeps its aspect ratio when used as a fill/background.
        var drawingBrushElement = new XElement(NsDef + "DrawingBrush",
            new XAttribute(NsX + "Key", key),
            new XAttribute("Stretch", "Uniform"),
            new XAttribute("Drawing", $"{{StaticResource {key}DrawingGroup}}"));

        var entries = new List<XElement>(geometryElements.Count + 2);
        entries.AddRange(geometryElements);
        entries.Add(drawingGroupRoot);
        entries.Add(drawingBrushElement);
        return entries;
    }

    /// <summary>
    /// Pulls the Geometry="F1 ..." value out of every GeometryDrawing found anywhere under
    /// <paramref name="drawingGroupRoot"/> into its own top-level &lt;Geometry x:Key="..."&gt;
    /// resource, and rewrites the GeometryDrawing to reference it via StaticResource.
    /// Numbers the keys (Geometry1, Geometry2, ...) only when there is more than one.
    /// </summary>
    private static List<XElement> ExtractGeometries(XElement drawingGroupRoot, string key)
    {
        var geometryAttributes = drawingGroupRoot.Descendants()
            .Where(e => e.Name.LocalName == "GeometryDrawing")
            .SelectMany(e => e.Attributes())
            .Where(a => a.Name.LocalName == "Geometry")
            .ToList();

        var result = new List<XElement>(geometryAttributes.Count);
        for (var i = 0; i < geometryAttributes.Count; i++)
        {
            var attribute = geometryAttributes[i];
            var geometryKey = geometryAttributes.Count > 1 ? $"{key}Geometry{i + 1}" : $"{key}Geometry";
            result.Add(new XElement(NsDef + "Geometry", new XAttribute(NsX + "Key", geometryKey), attribute.Value));
            attribute.Value = $"{{StaticResource {geometryKey}}}";
        }
        return result;
    }

    // ----------------------------------------------------------------------------
    // Geometry / GeometryGroup mode
    // ----------------------------------------------------------------------------

    private static IReadOnlyList<XElement> BuildGeometryEntries(Geometry? union, string key, Size? canvasSize)
    {
        var figures = union is null ? string.Empty : FormatUnion(union, canvasSize);
        return new[] { new XElement(NsDef + "Geometry", new XAttribute(NsX + "Key", key), figures) };
    }

    /// <summary>
    /// Boolean-unions every geometry in the drawing into one solid outline, honouring the
    /// full transform chain (group and geometry transforms) so rotated/flipped icons keep
    /// their orientation, and each part's own fill rule (so genuine holes stay holes).
    /// Overlaps merge into solid instead of cancelling out. The result is one monochrome,
    /// recolorable Geometry.
    /// </summary>
    private static Geometry? BuildUnionGeometry(DrawingGroup drawingGroup)
    {
        Geometry? combined = null;

        void Visit(Drawing drawing, Matrix parent)
        {
            switch (drawing)
            {
                case DrawingGroup group:
                    var childParent = group.Transform is { } gt ? Matrix.Multiply(gt.Value, parent) : parent;
                    foreach (var child in group.Children)
                    {
                        Visit(child, childParent);
                    }

                    break;

                case GeometryDrawing { Geometry: { } geometry }:
                    var matrix = geometry.Transform is { } t ? Matrix.Multiply(t.Value, parent) : parent;
                    var part = geometry.Clone();
                    part.Transform = new MatrixTransform(matrix);
                    // Combine (even the first geometry, against Empty) bakes the transform into
                    // the resulting path data. Assigning a single geometry directly instead would
                    // keep its Transform as a separate property, which the path-data serializer
                    // then drops - leaving rotated/flipped single-path icons wrongly oriented.
                    combined = combined is null
                        ? Geometry.Combine(Geometry.Empty, part, GeometryCombineMode.Union, null)
                        : Geometry.Combine(combined, part, GeometryCombineMode.Union, null);
                    break;
            }
        }

        Visit(drawingGroup, Matrix.Identity);
        return combined;
    }

    private static string FormatUnion(Geometry union, Size? canvasSize)
    {
        // ToPathDataString prefixes the fill rule ("F1"/"F0"); strip it so we can prepend the
        // (invisible) canvas-sizing figures and re-assert Nonzero on the merged result.
        var body = StripFillRulePrefix(ToPathDataString(union));

        if (canvasSize is { Width: > 0, Height: > 0 } size)
        {
            // Two zero-area corner figures (origin and far corner) make the geometry's bounds
            // span the whole viewBox again, so the icon keeps its intended size/padding.
            var w = size.Width.ToString(CultureInfo.InvariantCulture);
            var h = size.Height.ToString(CultureInfo.InvariantCulture);
            return $"F1 M{w},{h} Z M0,0 Z {body}";
        }

        return "F1 " + body;
    }

    private static string StripFillRulePrefix(string pathData)
    {
        var trimmed = pathData.TrimStart();
        if (trimmed.Length >= 2 && trimmed[0] == 'F' && (trimmed[1] == '0' || trimmed[1] == '1'))
        {
            return trimmed.Substring(2).TrimStart();
        }

        return trimmed;
    }

    // ----------------------------------------------------------------------------
    // SVG reading (SharpVectors)
    // ----------------------------------------------------------------------------

    private static DrawingGroup ReadSvgAsDrawingGroup(string filePath)
    {
        var settings = new WpfDrawingSettings
        {
            IncludeRuntime = false,
            // Convert any text in the SVG into geometry outlines, so the resulting
            // resource dictionary never depends on a font being installed at runtime.
            TextAsGeometry = true,
            OptimizePath = true,
        };
        var reader = new FileSvgReader(settings);

        var fullPath = Path.GetFullPath(filePath);
        using Stream sourceStream = IsSvgz(fullPath)
            ? new GZipStream(File.OpenRead(fullPath), CompressionMode.Decompress, false)
            : File.OpenRead(fullPath);

        var doc = XDocument.Load(sourceStream);
        FixIds(doc.Root); // Works around a SharpVectors issue with ids/paths that start with a digit or contain a "/".

        using var buffer = new MemoryStream();
        doc.Save(buffer);
        buffer.Position = 0;
        reader.Read(buffer);
        return reader.Drawing;
    }

    private static bool IsSvgz(string path) =>
        string.Equals(Path.GetExtension(path), ".svgz", StringComparison.OrdinalIgnoreCase);

    private static void FixIds(XElement? root)
    {
        if (root is null)
            return;
        var idAttributes = root.DescendantsAndSelf()
            .SelectMany(d => d.Attributes())
            .Where(a => string.Equals(a.Name.LocalName, "id", StringComparison.OrdinalIgnoreCase));
        foreach (var attribute in idAttributes)
        {
            var value = attribute.Value;
            if (value.Length > 0 && char.IsDigit(value[0]))
                value = "_" + value;
            attribute.Value = value.Replace("/", "_");
        }
    }

    private static string WpfObjectToXamlString(object wpfObject)
    {
        var writer = new XmlXamlWriter(new WpfDrawingSettings { IncludeRuntime = false });
        return writer.Save(wpfObject);
    }

    // ----------------------------------------------------------------------------
    // Canvas-size preservation (adds two invisible corner points to every PathGeometry)
    // ----------------------------------------------------------------------------

    private static void SetSizeToGeometries(DrawingGroup drawingGroup)
    {
        var size = GetSizeFromDrawingGroup(drawingGroup);
        if (!size.HasValue)
            return;
        foreach (var geometry in GetPathGeometries(drawingGroup))
            SizeGeometry(geometry, size.Value);
    }

    private static IEnumerable<PathGeometry> GetPathGeometries(Drawing drawing)
    {
        var result = new List<PathGeometry>();
        void Visit(Drawing d)
        {
            switch (d)
            {
                case DrawingGroup group:
                    foreach (var child in group.Children)
                        Visit(child);
                    break;
                case GeometryDrawing { Geometry: PathGeometry pathGeometry }:
                    result.Add(pathGeometry);
                    break;
            }
        }
        Visit(drawing);
        return result;
    }

    private static void SizeGeometry(PathGeometry geometry, Size size)
    {
        if (size.Width <= 0 || size.Height <= 0)
            return;
        PathFigure[] sizeFigures =
        {
            new(new Point(size.Width, size.Height), Enumerable.Empty<PathSegment>(), true),
            new(new Point(0, 0), Enumerable.Empty<PathSegment>(), true),
        };
        // Prepend two invisible, zero-area figures (one at the icon's full declared size,
        // one at the origin) so Geometry.Bounds always spans the whole viewBox.
        geometry.Figures = new PathFigureCollection(sizeFigures.Concat(geometry.Figures));
    }

    private static Size? GetSizeFromDrawingGroup(DrawingGroup drawingGroup)
    {
        var subGroup = drawingGroup.Children.OfType<DrawingGroup>().FirstOrDefault(c => c.ClipGeometry != null);
        return subGroup?.ClipGeometry.Bounds.Size;
    }

    private static void RemoveObjectNames(DrawingGroup drawingGroup)
    {
        if (drawingGroup.GetValue(FrameworkElement.NameProperty) != null)
            drawingGroup.SetValue(FrameworkElement.NameProperty, null);
        foreach (var child in drawingGroup.Children)
        {
            if (child.GetValue(FrameworkElement.NameProperty) != null)
                child.SetValue(FrameworkElement.NameProperty, null);
            if (child is DrawingGroup childGroup)
                RemoveObjectNames(childGroup);
        }
    }

    // ----------------------------------------------------------------------------
    // XAML text beautification (turns SharpVectors' verbose output into the compact shape shown above)
    // ----------------------------------------------------------------------------

    private static void InlineClipping(XElement drawingElement)
    {
        var clipElement = GetClipElement(drawingElement, out var clipRect);
        if (clipElement is null || clipElement.Parent?.Name.LocalName != "DrawingGroup")
            return;
        clipElement.Parent.Add(new XAttribute("ClipGeometry",
            string.Format(CultureInfo.InvariantCulture, "M{0},{1} V{2} H{3} V{1} H{0} Z",
                clipRect.Left, clipRect.Top, clipRect.Bottom, clipRect.Right)));
        clipElement.Remove();
    }

    private static XElement? GetClipElement(XElement drawingGroupElement, out Rect rect)
    {
        rect = default;
        var clipElement = drawingGroupElement.Descendants(NsDef + "DrawingGroup.ClipGeometry").FirstOrDefault();
        var rectangleElement = clipElement?.Element(NsDef + "RectangleGeometry");
        var rectAttribute = rectangleElement?.Attribute("Rect");
        if (rectAttribute is null)
            return null;
        rect = Rect.Parse(rectAttribute.Value);
        return clipElement;
    }

    private static void RemoveCascadedDrawingGroup(XElement drawingElement)
    {
        // When a DrawingGroup contains nothing but a single other DrawingGroup, fold the
        // inner one into the outer one, dropping the redundant nesting level.
        foreach (var drawingGroup in drawingElement.DescendantsAndSelf(NsDef + "DrawingGroup").ToList())
        {
            var children = drawingGroup.Elements().ToList();
            if (children.Count != 1 || children[0].Name.LocalName != "DrawingGroup")
                continue;

            var subGroup = children[0];
            var subGroupAttributeNames = subGroup.Attributes().Select(a => a.Name).ToHashSet();
            var groupAttributeNames = drawingGroup.Attributes().Select(a => a.Name).ToHashSet();
            if (subGroupAttributeNames.Overlaps(groupAttributeNames))
                continue; // would clash, e.g. both define a ClipGeometry - leave as-is.

            drawingGroup.Add(subGroup.Attributes());
            drawingGroup.Add(subGroup.Elements());
            subGroup.Remove();
        }
    }

    private static void CollapsePathGeometries(XElement drawingElement)
    {
        // <GeometryDrawing><GeometryDrawing.Geometry><PathGeometry FillRule="Nonzero" Figures="..."/></GeometryDrawing.Geometry></GeometryDrawing>
        // becomes:
        // <GeometryDrawing Geometry="F1 ..."/>
        //
        // SharpVectors doesn't always emit a PathGeometry for simple SVG primitives - a plain
        // <rect>/<circle>/<ellipse>/<line> is frequently kept as its native RectangleGeometry/
        // EllipseGeometry/LineGeometry. Only PathGeometry used to be collapsed here, so those
        // shapes never got a "Geometry" attribute and were silently invisible to Geometry-mode
        // (BuildGeometryEntries only reads that attribute) - the icon, or part of it, would
        // simply vanish even though DrawingImage mode still rendered it fine (it keeps the
        // whole element tree, collapsed or not). Handling all four shape kinds here fixes that.
        CollapseGeometryElements(drawingElement, "PathGeometry", ConvertPathGeometryElement);
        CollapseGeometryElements(drawingElement, "RectangleGeometry", ConvertRectangleGeometryElement);
        CollapseGeometryElements(drawingElement, "EllipseGeometry", ConvertEllipseGeometryElement);
        CollapseGeometryElements(drawingElement, "LineGeometry", ConvertLineGeometryElement);
    }

    private static void CollapseGeometryElements(XElement drawingElement, string localName, Func<XElement, string?> convert)
    {
        foreach (var geometryElement in drawingElement.Descendants(NsDef + localName).ToList())
        {
            if (geometryElement.Parent?.Parent?.Name.LocalName != "GeometryDrawing")
                continue;

            var pathData = convert(geometryElement);
            if (pathData is null)
                continue;

            geometryElement.Parent.Parent.Add(new XAttribute("Geometry", pathData));
            geometryElement.Parent.Remove();
        }
    }

    private static string? ConvertPathGeometryElement(XElement pathGeometry)
    {
        var attributeNames = pathGeometry.Attributes().Select(a => a.Name.LocalName).ToList();
        var figuresAttribute = pathGeometry.Attribute("Figures");
        if (figuresAttribute is null || attributeNames.Count > 2)
            return null;

        var figures = figuresAttribute.Value;
        var fillRuleAttribute = pathGeometry.Attribute("FillRule");
        if (fillRuleAttribute != null)
            figures = (fillRuleAttribute.Value == "Nonzero" ? "F1 " : "F0 ") + figures;
        return figures;
    }

    private static string? ConvertRectangleGeometryElement(XElement element)
    {
        // Only handle the plain case (Rect, optionally rounded corners) - if SharpVectors
        // also set e.g. a Transform here, bail out rather than risk silently dropping it.
        var rectAttribute = element.Attribute("Rect");
        if (rectAttribute is null || element.Attributes().Count() > 3)
            return null;
        try
        {
            var rect = Rect.Parse(rectAttribute.Value);
            var radiusX = ParseDoubleAttribute(element, "RadiusX") ?? 0;
            var radiusY = ParseDoubleAttribute(element, "RadiusY") ?? 0;
            return "F1 " + ToPathDataString(new RectangleGeometry(rect, radiusX, radiusY));
        }
        catch
        {
            return null;
        }
    }

    private static string? ConvertEllipseGeometryElement(XElement element)
    {
        var centerAttribute = element.Attribute("Center");
        if (centerAttribute is null || element.Attributes().Count() > 3)
            return null;
        try
        {
            var center = Point.Parse(centerAttribute.Value);
            var radiusX = ParseDoubleAttribute(element, "RadiusX") ?? 0;
            var radiusY = ParseDoubleAttribute(element, "RadiusY") ?? 0;
            return "F1 " + ToPathDataString(new EllipseGeometry(center, radiusX, radiusY));
        }
        catch
        {
            return null;
        }
    }

    private static string? ConvertLineGeometryElement(XElement element)
    {
        // NOTE: a <line> only ever has a stroke in SVG, never a fill - the shape genuinely
        // has zero area, so *filling* it (as Geometry-mode does; there's no Pen/stroke
        // concept in that mode) will legitimately render nothing. We still convert it - so it
        // no longer disappears silently and any *other* shapes in the same icon are unaffected
        // - but this specific case can't be made to visibly fill in without turning the stroke
        // itself into an outline (Geometry.GetWidenedPathGeometry), which isn't done here.
        var startAttribute = element.Attribute("StartPoint");
        var endAttribute = element.Attribute("EndPoint");
        if (startAttribute is null || endAttribute is null || element.Attributes().Count() > 2)
            return null;
        try
        {
            return "F1 " + ToPathDataString(new LineGeometry(Point.Parse(startAttribute.Value), Point.Parse(endAttribute.Value)));
        }
        catch
        {
            return null;
        }
    }

    private static double? ParseDoubleAttribute(XElement element, string name)
    {
        var attribute = element.Attribute(name);
        return attribute != null ? double.Parse(attribute.Value, CultureInfo.InvariantCulture) : null;
    }

    private static string ToPathDataString(Geometry geometry) =>
        (string)new System.Windows.Media.GeometryConverter().ConvertTo(null, CultureInfo.InvariantCulture, geometry, typeof(string))!;

    private static void SetKey(XElement element, string name)
    {
        var attributes = element.Attributes().ToList();
        attributes.Insert(0, new XAttribute(NsX + "Key", name));
        element.ReplaceAttributes(attributes);
    }
}
