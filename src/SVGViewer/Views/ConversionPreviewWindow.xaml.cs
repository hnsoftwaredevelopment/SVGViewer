using System.Windows;
using SVGViewer.ViewModels;

namespace SVGViewer.Views;

/// <summary>Shows colour/monochrome previews and the SVG/DrawingImage/Geometry code for one file.</summary>
public partial class ConversionPreviewWindow : Window
{
    public ConversionPreviewWindow(ConversionPreviewViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
