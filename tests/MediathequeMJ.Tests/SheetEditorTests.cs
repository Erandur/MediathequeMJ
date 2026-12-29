using System.IO;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels;
using MediathequeMJ.Presentation.ViewModels.Editors;

namespace MediathequeMJ.Tests;

public sealed class SheetEditorTests : IDisposable
{
    private readonly TemporaryLibrary _library = new();
    private readonly FakeDialogs _dialogs = new();

    public void Dispose() => _library.Dispose();

    private async Task<SheetEditorViewModel> OpenAsync(string? sheet)
    {
        _library.AddImage("a.png", sheet);
        await _library.ScanAsync();
        return new SheetEditorViewModel(await _library.GetAsync("a.png"), _library.Maps, _dialogs);
    }

    [Fact]
    public async Task Les_listes_se_saisissent_une_ligne_par_element()
    {
        var editor = await OpenAsync(null);
        editor.Tags = " forêt \r\n\r\nnuit\nForêt";

        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Null(editor.ErrorMessage);
        Assert.Equal(["forêt", "nuit"], (await _library.GetAsync("a.png")).Sheet!.Tags);
        Assert.Equal(0, _dialogs.Questions);
    }

    [Fact]
    public async Task Une_liste_non_modifiee_est_conservee_telle_quelle()
    {
        var editor = await OpenAsync("""{ "usages": ["ligne 1\nligne 2", ""] }""");
        editor.Description = "nouvelle";

        Assert.Equal(["ligne 1\nligne 2", ""], editor.ToDto().Usages);
    }

    [Fact]
    public async Task Refuser_le_remplacement_d_une_fiche_invalide_n_ecrit_rien()
    {
        var editor = await OpenAsync("{ cassé");
        editor.Description = "nouvelle";
        _dialogs.Answer = false;

        await editor.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1, _dialogs.Questions);
        Assert.Equal("{ cassé", File.ReadAllText(SheetStore.GetSheetPath(Path.Combine(_library.Images, "a.png"))));
    }

    [Fact]
    public async Task Fermer_ne_demande_confirmation_que_si_une_saisie_serait_perdue()
    {
        var editor = await OpenAsync("""{ "description": "x" }""");
        _dialogs.Answer = false;

        Assert.True(editor.CanClose());
        editor.Description = "y";
        Assert.False(editor.CanClose());
    }

    private sealed class FakeDialogs : IDialogService
    {
        public bool Answer { get; set; } = true;
        public int Questions { get; private set; }

        public bool Confirm(string message)
        {
            Questions++;
            return Answer;
        }

        public IReadOnlyList<string> PickFolders() => [];
        public bool EditSheet(SheetEditorViewModel editor) => false;
        public void ShowPreview(PreviewViewModel preview) { }
    }
}
