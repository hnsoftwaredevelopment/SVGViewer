using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SVGViewer.Localization;
using SVGViewer.Services;

namespace SVGViewer.ViewModels;

/// <summary>Which code the preview window shows: the raw SVG, or the three XAML outputs.</summary>
public enum PreviewCodeView
{
    Svg,
    DrawingImage,
    Geometry,
    DrawingBrush
}

/// <summary>
/// Backs the "preview &amp; XAML" window: shows a colour and a monochrome preview of one
/// SVG (using the same <see cref="SvgConverterLogic"/> as export) plus the raw SVG and both
/// generated XAML snippets, so the user can verify a conversion without exporting.
/// </summary>
public partial class ConversionPreviewViewModel : ObservableObject
{
    private readonly string _filePath;

    private ImageSource? _colorImage;
    private ImageSource? _monoImage;
    private string _svgText = string.Empty;
    private string _drawingImageXaml = string.Empty;
    private string _geometryXaml = string.Empty;
    private string _drawingBrushXaml = string.Empty;

    public ConversionPreviewViewModel(string filePath)
    {
        _filePath = filePath;
        WindowTitle = Loc.Format("PreviewWindowTitleFormat", Path.GetFileName(filePath));

        CodeChoices = new ObservableCollection<LocalizedChoice<PreviewCodeView>>
        {
            new(PreviewCodeView.Svg, "PreviewCodeSvg"),
            new(PreviewCodeView.DrawingImage, "PreviewCodeDrawingImage"),
            new(PreviewCodeView.Geometry, "PreviewCodeGeometry"),
            new(PreviewCodeView.DrawingBrush, "PreviewCodeDrawingBrush"),
        };
        _selectedCode = CodeChoices[1]; // default to DrawingImage

        _ = LoadAsync();
    }

    public string WindowTitle { get; }

    public ObservableCollection<LocalizedChoice<PreviewCodeView>> CodeChoices { get; }

    [ObservableProperty]
    private LocalizedChoice<PreviewCodeView> _selectedCode = null!;

    [ObservableProperty]
    private bool _showMonochrome;

    [ObservableProperty]
    private bool _isBusy = true;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>The preview image for the current colour/monochrome choice.</summary>
    public ImageSource? CurrentImage => ShowMonochrome ? _monoImage : _colorImage;

    /// <summary>The code text for the current SVG/DrawingImage/Geometry choice.</summary>
    public string CurrentCode => SelectedCode?.Value switch
    {
        PreviewCodeView.Svg => _svgText,
        PreviewCodeView.Geometry => _geometryXaml,
        PreviewCodeView.DrawingBrush => _drawingBrushXaml,
        _ => _drawingImageXaml,
    };

    partial void OnShowMonochromeChanged(bool value) => OnPropertyChanged(nameof(CurrentImage));

    partial void OnSelectedCodeChanged(LocalizedChoice<PreviewCodeView> value) => OnPropertyChanged(nameof(CurrentCode));

    [RelayCommand]
    private void CopyCode()
    {
        try
        {
            if (!string.IsNullOrEmpty(CurrentCode))
            {
                Clipboard.SetText(CurrentCode);
            }
        }
        catch (Exception ex)
        {
            Logger.Warn("Could not copy the code to the clipboard.", ex);
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            // Convert all formats in parallel (each is CPU-heavy for large SVGs), plus read
            // the raw source, so the wait is roughly the slowest one rather than their sum.
            var drawingImageTask = Task.Run(() => SvgConverterLogic.ConvertFile(_filePath,
                new SvgConversionOptions { Format = SvgOutputFormat.DrawingImage, PreserveCanvasSize = true }));
            var geometryTask = Task.Run(() => SvgConverterLogic.ConvertFile(_filePath,
                new SvgConversionOptions { Format = SvgOutputFormat.Geometry, PreserveCanvasSize = true }));
            var drawingBrushTask = Task.Run(() => SvgConverterLogic.ConvertFile(_filePath,
                new SvgConversionOptions { Format = SvgOutputFormat.DrawingBrush, PreserveCanvasSize = true }));
            var svgTask = Task.Run(() =>
            {
                try { return File.ReadAllText(_filePath); }
                catch { return string.Empty; }
            });

            await Task.WhenAll(drawingImageTask, geometryTask, drawingBrushTask, svgTask);

            var drawingImage = drawingImageTask.Result;
            var geometry = geometryTask.Result;
            var drawingBrush = drawingBrushTask.Result;
            var svg = svgTask.Result;

            _svgText = svg;

            _colorImage = drawingImage.Succeeded ? drawingImage.Preview : null;
            _drawingImageXaml = drawingImage.Succeeded ? FormatEntries(drawingImage) : "<!-- " + drawingImage.Error + " -->";
            _drawingBrushXaml = drawingBrush.Succeeded ? FormatEntries(drawingBrush) : "<!-- " + drawingBrush.Error + " -->";

            if (geometry.Succeeded)
            {
                _geometryXaml = FormatEntries(geometry);
                _monoImage = BuildMonochromeImage(geometry); // built here, on the UI thread
            }
            else
            {
                _geometryXaml = "<!-- " + geometry.Error + " -->";
            }

            OnPropertyChanged(nameof(CurrentImage));
            OnPropertyChanged(nameof(CurrentCode));
        }
        catch (Exception ex)
        {
            Logger.Error("Conversion preview failed.", ex);
            StatusMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string FormatEntries(SvgIconResult result) =>
        SvgConverterLogic.BuildResourceDictionary(new[] { result }).ToString();

    /// <summary>Renders the Geometry-mode output as a single solid, monochrome image.</summary>
    private static ImageSource? BuildMonochromeImage(SvgIconResult geometry)
    {
        if (geometry.XamlEntries.Count == 0)
        {
            return null;
        }

        var pathData = geometry.XamlEntries[0].Value;
        if (string.IsNullOrWhiteSpace(pathData))
        {
            return null;
        }

        try
        {
            var drawing = new GeometryDrawing(
                new SolidColorBrush(Color.FromRgb(0x24, 0x29, 0x2F)), null, Geometry.Parse(pathData));
            var group = new DrawingGroup();
            group.Children.Add(drawing);

            var image = new DrawingImage(group);
            if (image.CanFreeze)
            {
                image.Freeze();
            }

            return image;
        }
        catch
        {
            return null;
        }
    }
}
