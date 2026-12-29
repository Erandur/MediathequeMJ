namespace MediathequeMJ.Application.Scanning;

/// <summary>Images trouvées et dossiers qui n'ont pas pu être lus.</summary>
public sealed record ImageSearchResult(IReadOnlyCollection<string> Images, IReadOnlyList<string> InaccessibleFolders);

/// <summary>Cherche les images dans des dossiers et leurs sous-dossiers. Ne fait que lister, n'ouvre aucune image.</summary>
public sealed class ImageFinder
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp" };

    public ImageSearchResult Find(IEnumerable<string> folders, CancellationToken cancellationToken)
    {
        // Ensembles : un dossier choisi peut en contenir un autre.
        var images = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var inaccessible = new List<string>();
        var pending = new Stack<string>(folders);

        while (pending.TryPop(out var folder))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!visited.Add(folder))
                continue;

            try
            {
                foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (entry is FileInfo)
                    {
                        if (Extensions.Contains(entry.Extension))
                            images.Add(entry.FullName);
                    }
                    // Les liens peuvent former une boucle ; les dossiers système (corbeille) ne contiennent pas de cartes.
                    else if (!entry.Attributes.HasFlag(FileAttributes.System) && entry.LinkTarget is null)
                    {
                        pending.Push(entry.FullName);
                    }
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Security.SecurityException)
            {
                inaccessible.Add(folder);
            }
        }

        return new ImageSearchResult(images, inaccessible);
    }
}
