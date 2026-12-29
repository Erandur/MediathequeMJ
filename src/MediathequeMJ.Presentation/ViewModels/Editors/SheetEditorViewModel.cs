using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediathequeMJ.Application.Maps;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Presentation.Services;
using MediathequeMJ.Presentation.ViewModels.Options;

namespace MediathequeMJ.Presentation.ViewModels.Editors;

/// <summary>Formulaire d'une fiche. Les listes se saisissent à raison d'un élément par ligne.</summary>
public partial class SheetEditorViewModel : ObservableObject
{
    private static readonly SheetDto Empty = new("", "", MapEnvironment.Uncertain, MapMoment.Uncertain, [], [], [], []);

    private readonly MapDetailsDto _map;
    private readonly MapService _mapService;
    private readonly IDialogService _dialogService;
    private readonly SheetDto _original;

    public SheetEditorViewModel(MapDetailsDto map, MapService mapService, IDialogService dialogService)
    {
        _map = map;
        _mapService = mapService;
        _dialogService = dialogService;
        _original = map.Sheet ?? Empty;

        Title = $"Fiche de {map.FileName}";
        Warning = map.State == SheetState.Invalid ? $"{map.SheetError}\nEnregistrer remplacera le contenu du fichier." : null;
        _description = _original.Description;
        _placeType = _original.PlaceType;
        _environment = Environments.First(choice => choice.Value == _original.Environment);
        _moment = Moments.First(choice => choice.Value == _original.Moment);
        _usages = ToLines(_original.Usages);
        _tacticalAssets = ToLines(_original.TacticalAssets);
        _tags = ToLines(_original.Tags);
        _uncertainties = ToLines(_original.Uncertainties);
    }

    /// <summary>Demande à la fenêtre de se fermer, après l'enregistrement.</summary>
    public event EventHandler? Saved;

    public string Title { get; }
    public string? Warning { get; }

    public IReadOnlyList<Choice<MapEnvironment>> Environments { get; } =
        [.. new[] { MapEnvironment.Interior, MapEnvironment.Exterior, MapEnvironment.Mixed, MapEnvironment.Uncertain }.Select(value => new Choice<MapEnvironment>(value, value.ToLabel()))];

    public IReadOnlyList<Choice<MapMoment>> Moments { get; } =
        [.. new[] { MapMoment.Day, MapMoment.Night, MapMoment.Uncertain }.Select(value => new Choice<MapMoment>(value, value.ToLabel()))];

    [ObservableProperty]
    private string _description;

    [ObservableProperty]
    private string _placeType;

    [ObservableProperty]
    private Choice<MapEnvironment> _environment;

    [ObservableProperty]
    private Choice<MapMoment> _moment;

    [ObservableProperty]
    private string _usages;

    [ObservableProperty]
    private string _tacticalAssets;

    [ObservableProperty]
    private string _tags;

    [ObservableProperty]
    private string _uncertainties;

    [ObservableProperty]
    private string? _errorMessage;

    /// <summary>Indique si la fenêtre peut se fermer, en demandant confirmation si une saisie serait perdue.</summary>
    public bool CanClose() => !SaveCommand.IsRunning
        && (!HasChanges() || _dialogService.Confirm("Abandonner les modifications de cette fiche ?"));

    [RelayCommand]
    private async Task SaveAsync()
    {
        ErrorMessage = null;
        var sheet = ToDto();
        var expectedVersion = _map.SheetVersion;
        var replaceInvalid = false;
        try
        {
            while (true)
            {
                var result = await _mapService.SaveSheetAsync(_map.Id, sheet, expectedVersion, replaceInvalid);
                if (result.Outcome == SaveSheetOutcome.Saved)
                    break;

                var question = result.Outcome == SaveSheetOutcome.ChangedOnDisk
                    ? "Le fichier de cette fiche a changé depuis son dernier scan. Le remplacer par votre saisie ?"
                    : "Le fichier de cette fiche est invalide. Remplacer tout son contenu par votre saisie ?";
                if (!_dialogService.Confirm(question))
                    return;

                expectedVersion = result.CurrentVersion;
                replaceInvalid |= result.Outcome == SaveSheetOutcome.ExistingInvalid;
            }
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Windows refuse d'écrire la fiche : fichier en lecture seule ou dossier protégé.";
            return;
        }
        catch (Exception exception)
        {
            ErrorMessage = $"La fiche n'a pas pu être enregistrée : {exception.Message}";
            return;
        }
        Saved?.Invoke(this, EventArgs.Empty);
    }

    public SheetDto ToDto() => new(
        Description == _original.Description ? _original.Description : Description.Trim(),
        PlaceType == _original.PlaceType ? _original.PlaceType : PlaceType.Trim(),
        Environment.Value,
        Moment.Value,
        FromLines(Usages, _original.Usages),
        FromLines(TacticalAssets, _original.TacticalAssets),
        FromLines(Tags, _original.Tags),
        FromLines(Uncertainties, _original.Uncertainties));

    private bool HasChanges() => Description != _original.Description || PlaceType != _original.PlaceType
        || Environment.Value != _original.Environment || Moment.Value != _original.Moment
        || Usages != ToLines(_original.Usages) || TacticalAssets != ToLines(_original.TacticalAssets)
        || Tags != ToLines(_original.Tags) || Uncertainties != ToLines(_original.Uncertainties);

    private static string ToLines(IEnumerable<string> values) => string.Join(System.Environment.NewLine, values);

    /// <summary>Une liste non modifiée est rendue telle quelle : un élément contenant un saut de ligne n'est pas découpé.</summary>
    private static IReadOnlyList<string> FromLines(string text, IReadOnlyList<string> original) => text == ToLines(original)
        ? original
        : [.. text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.CurrentCultureIgnoreCase)];
}
