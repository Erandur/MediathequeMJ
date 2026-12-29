using System.Windows;
using MediathequeMJ.Presentation.ViewModels;
using Wpf.Ui.Controls;

namespace MediathequeMJ.Presentation.Views;

public partial class MainWindow : FluentWindow
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Assez large pour la grille et le détail, sans dépasser un petit écran.
        Width = Math.Min(1500, SystemParameters.WorkArea.Width);
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        Loaded += async (_, _) => await viewModel.InitializeAsync();
    }
}
