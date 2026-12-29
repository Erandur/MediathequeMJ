using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels.Display;
using MediathequeMJ.Presentation.ViewModels.Messages;
using MediathequeMJ.Presentation.ViewModels.Options;

namespace MediathequeMJ.Presentation.ViewModels;

/// <summary>Recherche, filtres et grille de vignettes.</summary>
public partial class GalleryViewModel : ObservableObject, IRecipient<LibraryChangedMessage>
{
    private static readonly TimeSpan TypingDelay = TimeSpan.FromMilliseconds(250);

    private readonly MapService _mapService;
    private readonly ImageLoader _imageLoader;
    private int _searchVersion;
    private bool _isReplacingMaps;

    public GalleryViewModel(MapService mapService, ImageLoader imageLoader)
    {
        _mapService = mapService;
        _imageLoader = imageLoader;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    [ObservableProperty]
    private string _searchText = "";

    [ObservableProperty]
    private bool _withoutSheetOnly;

    /// <summary>Remplacée d'un bloc : ajouter des milliers d'éléments un à un figerait la grille.</summary>
    [ObservableProperty]
    private IReadOnlyList<MapCardViewModel> _maps = [];

    [ObservableProperty]
    private MapCardViewModel? _selectedMap;

    [ObservableProperty]
    private string? _resultText;

    [ObservableProperty]
    private string? _emptyMessage;

    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Séparé d'<see cref="ErrorMessage"/> : la recherche reste possible quand « filtres.txt » est incorrect.</summary>
    [ObservableProperty]
    private string? _filtersErrorMessage;

    public ObservableCollection<FilterGroupViewModel> FilterGroups { get; } = [];

    partial void OnSearchTextChanged(string value) => _ = SearchAsync(TypingDelay);

    partial void OnWithoutSheetOnlyChanged(bool value) => _ = SearchAsync(TimeSpan.Zero);

    partial void OnSelectedMapChanged(MapCardViewModel? value)
    {
        if (!_isReplacingMaps)
            WeakReferenceMessenger.Default.Send(new MapSelectedMessage(value?.Id));
    }

    public Task InitializeAsync() => ReloadAsync();

    public void Receive(LibraryChangedMessage message) => _ = ReloadAsync();

    [RelayCommand]
    private void ClearFilters()
    {
        foreach (var filter in FilterGroups.SelectMany(group => group.Filters))
            filter.IsChecked = false;
        WithoutSheetOnly = false;
        SearchText = "";
    }

    private async Task ReloadAsync()
    {
        try
        {
            var panel = await _mapService.GetFiltersAsync();
            var previous = FilterGroups.ToDictionary(group => group.Name, StringComparer.OrdinalIgnoreCase);
            FilterGroups.Clear();
            foreach (var group in panel.Groups)
                FilterGroups.Add(new FilterGroupViewModel(group, previous.GetValueOrDefault(group.Name), () => _ = SearchAsync(TimeSpan.Zero)));
            FiltersErrorMessage = panel.Error;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Lecture des filtres impossible : {exception.Message}";
            return;
        }
        await SearchAsync(TimeSpan.Zero);
    }

    private async Task SearchAsync(TimeSpan delay)
    {
        // Seule la dernière demande compte : une réponse tardive ne doit pas remplacer un résultat plus récent.
        var version = ++_searchVersion;
        try
        {
            if (delay > TimeSpan.Zero)
                await Task.Delay(delay);
            if (version != _searchVersion)
                return;

            var filter = new MapFilter(SearchText, [.. FilterGroups.SelectMany(group => group.ToConditions())], WithoutSheetOnly);
            var maps = await _mapService.SearchAsync(filter);
            if (version != _searchVersion)
                return;

            ErrorMessage = null;
            ShowMaps(maps);
            ResultText = maps.Count == 1 ? "1 image" : $"{maps.Count} images";
            EmptyMessage = maps.Count > 0 ? null
                : string.IsNullOrWhiteSpace(filter.Text) && filter.Conditions!.Count == 0 && !filter.WithoutSheet
                    ? "La médiathèque est vide. Ajoutez un dossier de battlemaps pour commencer."
                    : "Aucune image ne correspond à cette recherche.";
        }
        catch (Exception exception)
        {
            ErrorMessage = $"La recherche a échoué : {exception.Message}";
        }
    }

    private void ShowMaps(IReadOnlyList<MapSummaryDto> maps)
    {
        var selectedId = SelectedMap?.Id;
        _isReplacingMaps = true;
        try
        {
            Maps = [.. maps.Select(map => new MapCardViewModel(map, _imageLoader))];
            SelectedMap = Maps.FirstOrDefault(map => map.Id == selectedId);
        }
        finally
        {
            _isReplacingMaps = false;
        }

        // L'image reste souvent sélectionnée : inutile alors de recharger son aperçu.
        if (SelectedMap?.Id != selectedId)
            WeakReferenceMessenger.Default.Send(new MapSelectedMessage(SelectedMap?.Id));
    }
}
