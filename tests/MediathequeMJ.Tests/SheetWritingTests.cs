using System.IO;
using System.Text;
using System.Text.Json;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Tests;

public sealed class SheetWritingTests : IDisposable
{
    private static readonly SheetDto Sheet = new("Crypte « oubliée » & l'autel", "crypte", MapEnvironment.Interior, MapMoment.Uncertain,
        ["exploration"], [], ["mort-vivant", "crypte"], []);

    private readonly TemporaryLibrary _library = new();

    public void Dispose() => _library.Dispose();

    [Fact]
    public async Task Cree_une_fiche_au_format_attendu()
    {
        var image = _library.AddImage("crypte.webp");
        await _library.ScanAsync();
        var map = await _library.GetAsync("crypte.webp");

        var result = await _library.Maps.SaveSheetAsync(map.Id, Sheet, map.SheetVersion);

        Assert.Equal(SaveSheetOutcome.Saved, result.Outcome);
        var bytes = File.ReadAllBytes(SheetStore.GetSheetPath(image));
        Assert.Equal((byte)'{', bytes[0]);
        var text = Encoding.UTF8.GetString(bytes);
        Assert.Contains("Crypte « oubliée » & l'autel", text);
        Assert.Contains("\"environnement\": \"intérieur\"", text);
        using var json = JsonDocument.Parse(text);
        Assert.Equal(["description", "typeLieu", "environnement", "moment", "usages", "atoutsTactiques", "etiquettes", "incertitudes"],
            json.RootElement.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public async Task Une_modification_est_relue_et_retrouvee_par_la_recherche()
    {
        _library.AddImage("a.png", """{ "description": "ancienne", "etiquettes": ["vieux"] }""");
        await _library.ScanAsync();
        var map = await _library.GetAsync("a.png");

        await _library.Maps.SaveSheetAsync(map.Id, Sheet, map.SheetVersion);

        var saved = await _library.GetAsync("a.png");
        Assert.Equal(Sheet.Description, saved.Sheet!.Description);
        Assert.Equal(Sheet.Tags, saved.Sheet.Tags);
        Assert.Equal(["a.png"], await _library.SearchAsync("oubliee"));
        Assert.Empty(await _library.SearchAsync("ancienne"));
        Assert.Equal(["a.png"], await _library.SearchAsync(tags: ["crypte", "mort-vivant"]));
        Assert.Empty(await _library.SearchAsync(tags: ["vieux"]));
    }

    [Fact]
    public void Conserve_les_champs_inconnus()
    {
        var image = _library.AddImage("a.png", """{ "source": { "auteur": "Zoé" }, "description": "avant" }""");

        _library.Store.Write(image, new MapSheet { Description = "après" });

        using var json = JsonDocument.Parse(File.ReadAllText(SheetStore.GetSheetPath(image)));
        Assert.Equal("Zoé", json.RootElement.GetProperty("source").GetProperty("auteur").GetString());
        Assert.Equal("après", json.RootElement.GetProperty("description").GetString());
    }

    [Fact]
    public async Task N_ecrase_pas_une_fiche_modifiee_ailleurs_sans_confirmation()
    {
        var image = _library.AddImage("a.png", """{ "description": "avant" }""");
        await _library.ScanAsync();
        var map = await _library.GetAsync("a.png");
        const string external = """{ "description": "modifiée ailleurs" }""";
        File.WriteAllText(SheetStore.GetSheetPath(image), external);

        var refused = await _library.Maps.SaveSheetAsync(map.Id, Sheet, map.SheetVersion);

        Assert.Equal(SaveSheetOutcome.ChangedOnDisk, refused.Outcome);
        Assert.Equal(external, File.ReadAllText(SheetStore.GetSheetPath(image)));

        var confirmed = await _library.Maps.SaveSheetAsync(map.Id, Sheet, refused.CurrentVersion);
        Assert.Equal(SaveSheetOutcome.Saved, confirmed.Outcome);
    }

    [Fact]
    public async Task N_ecrase_pas_une_fiche_invalide_sans_confirmation()
    {
        var image = _library.AddImage("a.png", "{ cassé");
        await _library.ScanAsync();
        var map = await _library.GetAsync("a.png");

        var refused = await _library.Maps.SaveSheetAsync(map.Id, Sheet, map.SheetVersion);

        Assert.Equal(SaveSheetOutcome.ExistingInvalid, refused.Outcome);
        Assert.Equal("{ cassé", File.ReadAllText(SheetStore.GetSheetPath(image)));

        var confirmed = await _library.Maps.SaveSheetAsync(map.Id, Sheet, refused.CurrentVersion, replaceInvalid: true);
        Assert.Equal(SaveSheetOutcome.Saved, confirmed.Outcome);
        Assert.Equal(SheetState.Valid, (await _library.GetAsync("a.png")).State);
    }

    [Fact]
    public void Un_echec_d_ecriture_laisse_la_fiche_intacte_et_aucun_fichier_temporaire()
    {
        var image = _library.AddImage("a.png", """{ "description": "avant" }""");
        var sheetPath = SheetStore.GetSheetPath(image);
        using (new FileStream(sheetPath, FileMode.Open, FileAccess.Read, FileShare.Read))
            Assert.ThrowsAny<Exception>(() => _library.Store.Write(image, new MapSheet { Description = "après" }));

        Assert.Contains("avant", File.ReadAllText(sheetPath));
        Assert.Equal(2, Directory.GetFiles(_library.Images).Length);
    }
}
