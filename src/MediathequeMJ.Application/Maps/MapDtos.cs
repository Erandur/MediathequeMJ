using MediathequeMJ.Application.Filters;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Application.Maps;

/// <summary>Image de la grille.</summary>
public sealed record MapSummaryDto(long Id, string Path, string FileName, SheetState State);

/// <summary>Image sélectionnée, avec le contenu de sa fiche si elle est valide.</summary>
public sealed record MapDetailsDto(long Id, string Path, string FileName, string Folder, SheetState State, string? SheetError, string? SheetVersion, SheetDto? Sheet);

public sealed record SheetDto(
    string Description,
    string PlaceType,
    MapEnvironment Environment,
    MapMoment Moment,
    IReadOnlyList<string> Usages,
    IReadOnlyList<string> TacticalAssets,
    IReadOnlyList<string> Tags,
    IReadOnlyList<string> Uncertainties);

/// <summary>
/// Critères de recherche. Les conditions se cumulent (ET) ; dans une condition, un seul filtre suffit (OU).
/// </summary>
public sealed record MapFilter(string? Text = null, IReadOnlyCollection<IReadOnlyCollection<FilterDefinition>>? Conditions = null, bool WithoutSheet = false);

public enum SaveSheetOutcome
{
    Saved,

    /// <summary>Le fichier a changé depuis l'ouverture de la fiche.</summary>
    ChangedOnDisk,

    /// <summary>Le fichier existant est invalide : l'enregistrer effacerait son contenu.</summary>
    ExistingInvalid,
}

/// <summary><c>CurrentVersion</c> désigne le fichier présent sur le disque ; à renvoyer pour confirmer son remplacement.</summary>
public sealed record SaveSheetResult(SaveSheetOutcome Outcome, string? CurrentVersion);
