using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels.Display;
using MediathequeMJ.Presentation.ViewModels.Editors;
using MediathequeMJ.Presentation.ViewModels.Messages;

namespace MediathequeMJ.Presentation.ViewModels;

/// <summary>Aperçu et fiche de l'image sélectionnée.</summary>
public partial class DetailsViewModel : ObservableObject,
    IRecipient<MapSelectedMessage>, IRecipient<LibraryChangedMessage>, IRecipient<ScanStateMessage>
{
    private const int PreviewSize = 900;

    private readonly MapService _mapService;
    private readonly ImageLoader _imageLoader;
    private readonly IDialogService _dialogService;
    private int _loadVersion;
    private bool _isScanning;

    public DetailsViewModel(MapService mapService, ImageLoader imageLoader, IDialogService dialogService)
    {
        _mapService = mapService;
        _imageLoader = imageLoader;
        _dialogService = dialogService;
        WeakReferenceMessenger.Default.RegisterAll(this);
    }

    [ObservableProperty]
    private MapDetailsDto? _map;

    [ObservableProperty]
    private SheetDisplay? _sheet;

    [ObservableProperty]
    private BitmapSource? _preview;

    [ObservableProperty]
    private string? _previewMessage;

    [ObservableProperty]
    private string? _sheetMessage;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string _editLabel = "";

    partial void OnMapChanged(MapDetailsDto? value)
    {
        Sheet = value?.Sheet is { } sheet ? new SheetDisplay(sheet) : null;
        SheetMessage = value?.State == SheetState.Missing ? "Cette image n'a pas de fiche." : value?.SheetError;
        EditLabel = value?.State == SheetState.Valid ? "Modifier la fiche" : "Créer la fiche";
        EditSheetCommand.NotifyCanExecuteChanged();
        EnlargeCommand.NotifyCanExecuteChanged();
    }

    public void Receive(MapSelectedMessage message) => _ = LoadAsync(message.MapId);

    public void Receive(LibraryChangedMessage message) => _ = LoadAsync(Map?.Id);

    public void Receive(ScanStateMessage message)
    {
        _isScanning = message.IsScanning;
        EditSheetCommand.NotifyCanExecuteChanged();
    }

    private bool CanEditSheet() => Map is not null && !_isScanning;

    private bool HasMap() => Map is not null;

    [RelayCommand(CanExecute = nameof(CanEditSheet))]
    private void EditSheet()
    {
        if (_dialogService.EditSheet(new SheetEditorViewModel(Map!, _mapService, _dialogService)))
            WeakReferenceMessenger.Default.Send(new LibraryChangedMessage());
    }

    [RelayCommand(CanExecute = nameof(HasMap))]
    private void Enlarge() => _dialogService.ShowPreview(new PreviewViewModel(Map!.FileName, Map.Path, _imageLoader));

    private async Task LoadAsync(long? id)
    {
        var version = ++_loadVersion;
        try
        {
            var map = id is null ? null : await _mapService.GetAsync(id.Value);
            if (version != _loadVersion)
                return;

            ErrorMessage = null;
            Preview = null;
            PreviewMessage = map is null ? null : "Chargement de l'aperçu…";
            Map = map;
            if (map is null)
                return;

            var preview = await _imageLoader.LoadAsync(map.Path, PreviewSize);
            if (version != _loadVersion)
                return;
            Preview = preview;
            PreviewMessage = preview is null ? PreviewViewModel.UnavailableMessage : null;
        }
        catch (Exception exception)
        {
            if (version == _loadVersion)
                ErrorMessage = $"Lecture de la fiche impossible : {exception.Message}";
        }
    }
}
