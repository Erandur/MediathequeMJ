using System.Windows;
using MediathequeMJ.Presentation.ViewModels;
using MediathequeMJ.Presentation.ViewModels.Editors;
using MediathequeMJ.Presentation.Views;
using Microsoft.Win32;

namespace MediathequeMJ.Presentation.Services;

public class DialogService : IDialogService
{
    public const string Caption = "MediathequeMJ";

    private static Window MainWindow => System.Windows.Application.Current.MainWindow;

    // Une question posée depuis l'éditeur doit s'afficher devant lui.
    private static Window ActiveWindow =>
        System.Windows.Application.Current.Windows.OfType<Window>().FirstOrDefault(window => window.IsActive) ?? MainWindow;

    public bool Confirm(string message) =>
        MessageBox.Show(ActiveWindow, message, Caption, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public IReadOnlyList<string> PickFolders()
    {
        var dialog = new OpenFolderDialog { Title = "Choisir un ou plusieurs dossiers de battlemaps", Multiselect = true };
        return dialog.ShowDialog(MainWindow) == true ? dialog.FolderNames : [];
    }

    public bool EditSheet(SheetEditorViewModel editor) => new SheetEditorWindow(editor) { Owner = MainWindow }.ShowDialog() == true;

    public void ShowPreview(PreviewViewModel preview) => new PreviewWindow(preview) { Owner = MainWindow }.ShowDialog();
}
