namespace MediathequeMJ.Presentation.ViewModels.Display;

/// <summary>Dossier choisi : son nom suffit à le reconnaître, là où un chemin long serait tronqué.</summary>
public class FolderDisplay(string path)
{
    public string Path { get; } = path;

    /// <summary>Le chemin lui-même pour la racine d'un disque, qui n'a pas de nom.</summary>
    public string Name { get; } = System.IO.Path.GetFileName(path) is { Length: > 0 } name ? name : path;
}
