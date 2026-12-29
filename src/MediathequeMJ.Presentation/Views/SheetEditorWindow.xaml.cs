using System.Windows;
using MediathequeMJ.Presentation.ViewModels.Editors;
using Wpf.Ui.Controls;

namespace MediathequeMJ.Presentation.Views;

public partial class SheetEditorWindow : FluentWindow
{
    public SheetEditorWindow(SheetEditorViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        MaxHeight = SystemParameters.WorkArea.Height;

        var isSaved = false;
        viewModel.Saved += (_, _) =>
        {
            isSaved = true;
            DialogResult = true;
        };
        Closing += (_, args) => args.Cancel = !isSaved && !viewModel.CanClose();
    }
}
