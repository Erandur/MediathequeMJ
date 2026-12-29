using System.IO;
using System.Text;
using MediathequeMJ.Application.Filters;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Application.Scanning;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Persistence;

namespace MediathequeMJ.Tests;

/// <summary>Dossier d'images et base jetables, supprimés à la fin du test.</summary>
public sealed class TemporaryLibrary : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("MediathequeMJ-").FullName;

    public TemporaryLibrary()
    {
        Images = Directory.CreateDirectory(Path.Combine(_root, "images")).FullName;
        var database = new LibraryDatabase(Path.Combine(_root, "test.db"));
        database.Initialize();
        var repository = new MapRepository(database);
        Library = new LibraryService(repository, new ImageFinder(), Store);
        Maps = new MapService(repository, Store, new FilterCatalog(FiltersPath));
    }

    public string Images { get; }
    public string FiltersPath => Path.Combine(_root, "filtres.txt");
    public SheetStore Store { get; } = new();
    public LibraryService Library { get; }
    public MapService Maps { get; }

    /// <summary>Crée une fausse image (contenu quelconque : le scan ne l'ouvre pas) et, au besoin, sa fiche.</summary>
    public string AddImage(string relativePath, string? sheet = null)
    {
        var path = Path.Combine(Images, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, $"image {relativePath}");
        if (sheet is not null)
            File.WriteAllText(SheetStore.GetSheetPath(path), sheet, new UTF8Encoding(false));
        return path;
    }

    public async Task<ScanReport> ScanAsync()
    {
        await Library.AddFoldersAsync([Images]);
        return await Library.ScanAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    public async Task<string[]> SearchAsync(string? text = null, string[]? tags = null, bool withoutSheet = false) =>
        [.. (await Maps.SearchAsync(new MapFilter(text, [.. (tags ?? []).Select(tag => new[] { new TagFilter(tag, [tag]) })], withoutSheet))).Select(map => map.FileName)];

    public async Task<string[]> SearchAsync(params FilterDefinition[][] conditions) =>
        [.. (await Maps.SearchAsync(new MapFilter(Conditions: conditions))).Select(map => map.FileName)];

    public async Task<MapDetailsDto> GetAsync(string fileName)
    {
        var summary = (await Maps.SearchAsync(new MapFilter())).Single(map => map.FileName == fileName);
        return (await Maps.GetAsync(summary.Id))!;
    }

    public void Dispose() => Directory.Delete(_root, true);
}
