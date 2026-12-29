using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using MediathequeMJ.Application.Scanning;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels.Display;
using MediathequeMJ.Presentation.ViewModels.Messages;

namespace MediathequeMJ.Presentation.ViewModels;

/// <summary>Dossiers choisis et scan.</summary>
public partial class FoldersViewModel(LibraryService libraryService, IDialogService dialogService) : ObservableObject
{
    private CancellationTokenSource? _cancellation;

    public ObservableCollection<FolderDisplay> Folders { get; } = [];

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private string? _statusText;

    [ObservableProperty]
    private string? _errorMessage;

    partial void OnIsScanningChanged(bool value)
    {
        AddFoldersCommand.NotifyCanExecuteChanged();
        RemoveFolderCommand.NotifyCanExecuteChanged();
        ScanCommand.NotifyCanExecuteChanged();
        CancelScanCommand.NotifyCanExecuteChanged();
        WeakReferenceMessenger.Default.Send(new ScanStateMessage(value));
    }

    public Task InitializeAsync() => ReloadFoldersAsync();

    private bool CanChange() => !IsScanning;

    private bool CanScan() => !IsScanning && Folders.Count > 0;

    [RelayCommand(CanExecute = nameof(CanChange))]
    private async Task AddFoldersAsync()
    {
        var folders = dialogService.PickFolders();
        if (folders.Count == 0)
            return;

        await libraryService.AddFoldersAsync(folders);
        await ReloadFoldersAsync();
        await ScanAsync();
    }

    [RelayCommand(CanExecute = nameof(CanChange))]
    private async Task RemoveFolderAsync(FolderDisplay folder)
    {
        if (!dialogService.Confirm($"Retirer ce dossier de la médiathèque ?\n\n{folder.Path}\n\nLes images et les fiches restent sur le disque."))
            return;

        await libraryService.RemoveFolderAsync(folder.Path);
        await ReloadFoldersAsync();
        StatusText = null;
        ErrorMessage = null;
        WeakReferenceMessenger.Default.Send(new LibraryChangedMessage());
    }

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync()
    {
        ErrorMessage = null;
        StatusText = "Recherche des images…";
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        IsScanning = true;
        try
        {
            var isRunning = true;
            var progress = new Progress<ScanProgress>(value =>
            {
                // Un dernier avancement peut arriver après le bilan.
                if (isRunning)
                    StatusText = $"Lecture des fiches : {value.Done} / {value.Total}";
            });

            try
            {
                var report = await libraryService.ScanAsync(progress, cancellation.Token);
                StatusText = $"{report.Images} image(s), dont {report.MissingSheets} sans fiche et {report.InvalidSheets} avec une fiche invalide.";
                if (report.InaccessibleFolders.Count > 0)
                    ErrorMessage = $"Dossier(s) inaccessible(s), déjà indexés conservés :\n{string.Join('\n', report.InaccessibleFolders)}";
            }
            finally
            {
                isRunning = false;
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan annulé : la médiathèque n'a pas changé.";
        }
        catch (Exception exception)
        {
            StatusText = null;
            ErrorMessage = $"Le scan a échoué : {exception.Message}";
        }
        finally
        {
            _cancellation = null;
            IsScanning = false;
        }
        WeakReferenceMessenger.Default.Send(new LibraryChangedMessage());
    }

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void CancelScan() => _cancellation?.Cancel();

    private async Task ReloadFoldersAsync()
    {
        var folders = await libraryService.GetFoldersAsync();
        Folders.Clear();
        foreach (var folder in folders)
            Folders.Add(new FolderDisplay(folder));
        ScanCommand.NotifyCanExecuteChanged();
    }
}
