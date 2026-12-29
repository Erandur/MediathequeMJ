namespace MediathequeMJ.Domain.Persistence;

public static class PathScope
{
    /// <summary>Indique si un fichier se trouve dans un dossier, à n'importe quelle profondeur (« C:\Cartes2 » n'est pas dans « C:\Cartes »).</summary>
    public static bool Contains(string folder, string path) =>
        path.StartsWith(Path.EndsInDirectorySeparator(folder) ? folder : folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
