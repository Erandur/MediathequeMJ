using System.IO;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Tests;

public sealed class ScanAndSearchTests : IDisposable
{
    private readonly TemporaryLibrary _library = new();

    public void Dispose() => _library.Dispose();

    private void AddSamples()
    {
        _library.AddImage("foret_01.png", """{ "description": "Une forêt dense", "environnement": "extérieur", "etiquettes": ["Forêt", "nuit"] }""");
        _library.AddImage(@"villes\auberge.JPG", """{ "description": "Au cœur de l'auberge", "usages": ["bagarre"], "etiquettes": ["forêt", "ville"] }""");
        _library.AddImage(@"villes\bas\port.webp");
        _library.AddImage("ruines.jpeg", "pas du json");
        _library.AddImage("notes.txt");
    }

    [Fact]
    public async Task Le_scan_est_recursif_et_signale_les_fiches_absentes_ou_invalides()
    {
        AddSamples();

        var report = await _library.ScanAsync();

        Assert.Equal((4, 1, 1), (report.Images, report.MissingSheets, report.InvalidSheets));
        Assert.Empty(report.InaccessibleFolders);
        Assert.Equal(["auberge.JPG", "foret_01.png", "port.webp", "ruines.jpeg"], await _library.SearchAsync());
        Assert.NotNull((await _library.GetAsync("ruines.jpeg")).SheetError);
    }

    [Theory]
    [InlineData("foret", "auberge.JPG", "foret_01.png")]
    [InlineData("FORÊT dens", "foret_01.png")]
    [InlineData("coeur", "auberge.JPG")]
    [InlineData("l'auberge", "auberge.JPG")]
    [InlineData("bagarre", "auberge.JPG")]
    [InlineData("exterieur", "foret_01.png")]
    [InlineData("port", "port.webp")]
    [InlineData("01", "foret_01.png")]
    [InlineData("dragon")]
    public async Task Recherche_plein_texte(string text, params string[] expected)
    {
        AddSamples();
        await _library.ScanAsync();

        Assert.Equal(expected, await _library.SearchAsync(text));
    }

    [Theory]
    [InlineData("\"")]
    [InlineData("foret\" OR (")]
    [InlineData("* - : ^ { }")]
    [InlineData("AND NOT NEAR(")]
    [InlineData("'; DROP TABLE maps; --")]
    public async Task Une_saisie_quelconque_ne_provoque_pas_d_erreur(string text)
    {
        AddSamples();
        await _library.ScanAsync();

        await _library.SearchAsync(text);
        Assert.Equal(4, (await _library.SearchAsync()).Length);
    }

    [Fact]
    public async Task Les_filtres_se_cumulent()
    {
        AddSamples();
        await _library.ScanAsync();

        Assert.Equal(["auberge.JPG", "foret_01.png"], await _library.SearchAsync(tags: ["forêt"]));
        Assert.Equal(["auberge.JPG"], await _library.SearchAsync(tags: ["forêt", "ville"]));
        Assert.Empty(await _library.SearchAsync("dense", ["ville"]));
        Assert.Equal(["port.webp", "ruines.jpeg"], await _library.SearchAsync(withoutSheet: true));
        Assert.Equal(["port.webp"], await _library.SearchAsync("port", withoutSheet: true));
    }

    [Fact]
    public async Task Un_nouveau_scan_suit_les_changements_du_disque()
    {
        AddSamples();
        await _library.ScanAsync();
        File.Delete(Path.Combine(_library.Images, "ruines.jpeg"));
        File.WriteAllText(SheetStore.GetSheetPath(Path.Combine(_library.Images, "villes", "bas", "port.webp")), """{ "description": "Quais" }""");

        await _library.ScanAsync();

        Assert.Empty(await _library.SearchAsync(withoutSheet: true));
        Assert.Equal(["port.webp"], await _library.SearchAsync("quais"));
        Assert.Equal(3, (await _library.SearchAsync()).Length);
    }

    [Fact]
    public async Task Un_dossier_inaccessible_est_signale_et_reste_indexe()
    {
        AddSamples();
        await _library.ScanAsync();
        Directory.Move(_library.Images, _library.Images + "-debranche");

        var report = await _library.ScanAsync();

        Assert.Equal([_library.Images], report.InaccessibleFolders);
        Assert.Equal(4, (await _library.SearchAsync()).Length);
    }

    [Fact]
    public async Task Retirer_un_dossier_garde_les_images_d_un_autre_dossier_choisi()
    {
        AddSamples();
        await _library.Library.AddFoldersAsync([Path.Combine(_library.Images, "villes") + @"\"]);
        await _library.ScanAsync();

        await _library.Library.RemoveFolderAsync(_library.Images);

        Assert.Equal(["auberge.JPG", "port.webp"], await _library.SearchAsync());
        Assert.True(File.Exists(Path.Combine(_library.Images, "foret_01.png")));
    }

    [Fact]
    public async Task Un_scan_annule_laisse_l_index_intact()
    {
        AddSamples();
        await _library.ScanAsync();
        _library.AddImage("nouvelle.png");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _library.Library.ScanAsync(cancellationToken: new CancellationToken(true)));

        Assert.Equal(4, (await _library.SearchAsync()).Length);
    }

    [Fact]
    public async Task Les_images_ne_sont_jamais_modifiees()
    {
        AddSamples();
        var before = Snapshot();

        await _library.ScanAsync();
        foreach (var map in await _library.Maps.SearchAsync(new()))
        {
            var details = (await _library.Maps.GetAsync(map.Id))!;
            await _library.Maps.SaveSheetAsync(map.Id, new("x", "y", MapEnvironment.Mixed, MapMoment.Day, [], [], ["z"], []), details.SheetVersion, true);
        }
        await _library.ScanAsync();
        await _library.Library.RemoveFolderAsync(_library.Images);

        Assert.Equal(before, Snapshot());
    }

    /// <summary>Chemin, date et contenu de tout ce qui n'est pas une fiche.</summary>
    private string[] Snapshot() =>
    [
        .. Directory.GetFiles(_library.Images, "*", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(SheetStore.Suffix)).Order()
            .Select(path => $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{Convert.ToHexString(File.ReadAllBytes(path))}"),
    ];
}
