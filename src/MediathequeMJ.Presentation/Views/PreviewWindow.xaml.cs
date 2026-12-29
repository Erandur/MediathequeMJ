using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using MediathequeMJ.Presentation.ViewModels;
using Wpf.Ui.Controls;

namespace MediathequeMJ.Presentation.Views;

/// <summary>Le zoom et le déplacement sont purement visuels : ils restent dans la vue.</summary>
public partial class PreviewWindow : FluentWindow
{
    private const double MaxZoom = 16;

    private Point _lastPosition;

    public PreviewWindow(PreviewViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += async (_, _) => await viewModel.InitializeAsync();
        PreviewKeyDown += (_, args) =>
        {
            if (args.Key == Key.Escape)
                Close();
        };
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        var matrix = View.Matrix;
        var zoom = Math.Clamp(matrix.M11 * (e.Delta > 0 ? 1.2 : 1 / 1.2), 1, MaxZoom);
        if (zoom <= 1)
        {
            View.Matrix = Matrix.Identity;
            return;
        }

        // Position relative à l'image, qui est centrée dans la zone et non calée sur son coin.
        var position = e.GetPosition(Viewport) - Origin();
        var factor = zoom / matrix.M11;
        matrix.ScaleAt(factor, factor, position.X, position.Y);
        View.Matrix = matrix;
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            View.Matrix = Matrix.Identity;
            return;
        }
        _lastPosition = e.GetPosition(Viewport);
        Viewport.CaptureMouse();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!Viewport.IsMouseCaptured || View.Matrix.IsIdentity)
            return;
        var position = e.GetPosition(Viewport);
        var matrix = View.Matrix;
        matrix.Translate(position.X - _lastPosition.X, position.Y - _lastPosition.Y);
        View.Matrix = matrix;
        _lastPosition = position;
    }

    private void OnMouseUp(object sender, MouseButtonEventArgs e) => Viewport.ReleaseMouseCapture();

    private Vector Origin()
    {
        var image = Viewport.Children[0];
        return new Vector((Viewport.ActualWidth - image.RenderSize.Width) / 2, (Viewport.ActualHeight - image.RenderSize.Height) / 2);
    }
}
