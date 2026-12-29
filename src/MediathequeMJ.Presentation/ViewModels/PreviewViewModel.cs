using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using MediathequeMJ.Presentation.Services;

namespace MediathequeMJ.Presentation.ViewModels;

/// <summary>Aperçu en grand. L'image est réduite à 4096 pixels au plus pour limiter la mémoire utilisée.</summary>
public partial class PreviewViewModel(string title, string path, ImageLoader imageLoader) : ObservableObject
{
    public const string UnavailableMessage = "Aperçu indisponible : image illisible ou introuvable.\nPour un fichier WEBP, vérifiez que l'extension « WebP Image Extension » de Windows est installée.";

    private const int MaxSize = 4096;

    public string Title { get; } = title;

    [ObservableProperty]
    private BitmapSource? _image;

    [ObservableProperty]
    private string? _message = "Chargement de l'image…";

    public async Task InitializeAsync()
    {
        Image = await imageLoader.LoadAsync(path, MaxSize);
        Message = Image is null ? UnavailableMessage : null;
    }
}
