using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Domain.Persistence;

namespace MediathequeMJ.Application.Scanning;

public sealed record ScanProgress(int Done, int Total);

public sealed record ScanReport(int Images, int MissingSheets, int InvalidSheets, IReadOnlyList<string> InaccessibleFolders);

/// <summary>Dossiers choisis et scan de leur contenu.</summary>
public sealed class LibraryService(MapRepository repository, ImageFinder imageFinder, SheetStore sheetStore)
{
    public Task<IReadOnlyList<string>> GetFoldersAsync() => Task.Run(repository.GetFolders);

    public Task AddFoldersAsync(IEnumerable<string> folders) => Task.Run(() =>
        repository.AddFolders(folders.Select(folder => Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)))));

    /// <summary>Retire un dossier de la médiathèque, sans toucher au disque.</summary>
    public Task RemoveFolderAsync(string folder) => Task.Run(() => repository.RemoveFolder(folder));

    /// <summary>L'index n'est modifié qu'à la fin : un scan annulé le laisse intact.</summary>
    public Task<ScanReport> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken cancellationToken = default) => Task.Run(() =>
    {
        var folders = repository.GetFolders();
        var found = imageFinder.Find(folders, cancellationToken);
        var maps = new List<BattleMap>(found.Images.Count);

        foreach (var path in found.Images)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var sheet = sheetStore.Read(path);
            maps.Add(new BattleMap
            {
                Path = path,
                State = sheet.State,
                SheetError = sheet.Error,
                SheetVersion = sheet.Version,
                Sheet = sheet.Sheet,
            });
            if (maps.Count % 50 == 0 || maps.Count == found.Images.Count)
                progress?.Report(new ScanProgress(maps.Count, found.Images.Count));
        }

        // Un disque débranché ne doit pas vider l'index.
        repository.Synchronize(maps, path =>
            found.InaccessibleFolders.Any(folder => PathScope.Contains(folder, path)));

        return new ScanReport(maps.Count, maps.Count(map => map.State == SheetState.Missing),
            maps.Count(map => map.State == SheetState.Invalid), found.InaccessibleFolders);
    }, cancellationToken);
}
