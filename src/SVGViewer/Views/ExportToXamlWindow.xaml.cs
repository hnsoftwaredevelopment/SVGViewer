using System.Windows;
using SVGViewer.ViewModels;

namespace SVGViewer.Views;

/// <summary>
/// Lets the user export one or more SVG files (or a whole folder) to a XAML resource
/// dictionary, reusing the SvgResourceConverter conversion engine. Self-contained: the
/// view model does the actual conversion and reports per-file results in the grid.
/// </summary>
public partial class ExportToXamlWindow : Window
{
    public ExportToXamlWindow(ExportToXamlViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
