using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Presentation.Services;

namespace MediathequeMJ.Presentation.ViewModels.Display;

/// <summary>
/// Carte de la grille. La vignette est chargée quand la grille l'affiche, et seulement gardée par référence faible :
/// hors de l'écran, sa mémoire est récupérable, sinon des milliers d'images resteraient chargées.
/// </summary>
public partial class MapCardViewModel(MapSummaryDto map, ImageLoader imageLoader) : ObservableObject
{
    private WeakReference<BitmapSource>? _thumbnail;
    private bool _isLoading;

    public long Id { get; } = map.Id;
    public string FileName { get; } = map.FileName;
    public string Path { get; } = map.Path;
    public bool IsSheetMissing { get; } = map.State == SheetState.Missing;
    public bool IsSheetInvalid { get; } = map.State == SheetState.Invalid;

    [ObservableProperty]
    private bool _isThumbnailUnavailable;

    public BitmapSource? Thumbnail
    {
        get
        {
            if (_thumbnail is not null && _thumbnail.TryGetTarget(out var thumbnail))
                return thumbnail;
            if (!_isLoading && !IsThumbnailUnavailable)
                _ = LoadThumbnailAsync();
            return null;
        }
    }

    private async Task LoadThumbnailAsync()
    {
        _isLoading = true;
        var thumbnail = await imageLoader.LoadThumbnailAsync(Path);
        _isLoading = false;
        if (thumbnail is null)
        {
            IsThumbnailUnavailable = true;
            return;
        }

        _thumbnail = new WeakReference<BitmapSource>(thumbnail);
        OnPropertyChanged(nameof(Thumbnail));
        GC.KeepAlive(thumbnail);
    }
}
