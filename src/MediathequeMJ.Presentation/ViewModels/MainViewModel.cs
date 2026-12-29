using System.Reflection;

namespace MediathequeMJ.Presentation.ViewModels;

/// <summary>Assemble les trois zones de la fenêtre.</summary>
public class MainViewModel(FoldersViewModel folders, GalleryViewModel gallery, DetailsViewModel details)
{
    public FoldersViewModel Folders { get; } = folders;
    public GalleryViewModel Gallery { get; } = gallery;
    public DetailsViewModel Details { get; } = details;
    public string Version { get; } = $"Version {Assembly.GetExecutingAssembly().GetName().Version}";

    public async Task InitializeAsync()
    {
        await Folders.InitializeAsync();
        await Gallery.InitializeAsync();
    }
}
