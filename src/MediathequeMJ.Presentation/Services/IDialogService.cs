using MediathequeMJ.Presentation.ViewModels;
using MediathequeMJ.Presentation.ViewModels.Editors;

namespace MediathequeMJ.Presentation.Services;

/// <summary>Fenêtres et questions, pour que les ViewModels ne dépendent pas de l'interface.</summary>
public interface IDialogService
{
    bool Confirm(string message);

    IReadOnlyList<string> PickFolders();

    /// <summary>Renvoie <c>true</c> si la fiche a été enregistrée.</summary>
    bool EditSheet(SheetEditorViewModel editor);

    void ShowPreview(PreviewViewModel preview);
}
