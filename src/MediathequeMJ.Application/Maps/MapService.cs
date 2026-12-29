using System.Globalization;
using MediathequeMJ.Application.Filters;
using MediathequeMJ.Application.Sheets;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;
using MediathequeMJ.Domain.Persistence;

namespace MediathequeMJ.Application.Maps;

/// <summary>Recherche des images, lecture et modification de leurs fiches.</summary>
public sealed class MapService(MapRepository repository, SheetStore sheetStore, FilterCatalog filterCatalog)
{
    // « carte 2 » avant « carte 10 ».
    private static readonly StringComparer NameOrder =
        StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);

    public Task<IReadOnlyList<MapSummaryDto>> SearchAsync(MapFilter filter) => Task.Run<IReadOnlyList<MapSummaryDto>>(() =>
    [
        .. repository.Search(new MapQuery(filter.Text, [.. (filter.Conditions ?? []).Select(condition => condition.Select(ToCriterion).ToList())], filter.WithoutSheet))
            .Select(map => new MapSummaryDto(map.Id, map.Path, Path.GetFileName(map.Path), map.State))
            .OrderBy(map => map.FileName, NameOrder).ThenBy(map => map.Path, NameOrder),
    ]);

    /// <summary>Filtres utiles à cette médiathèque : ceux qui ne trouveraient aucune image sont omis.</summary>
    public Task<FilterPanelDto> GetFiltersAsync() => Task.Run(() =>
    {
        var content = filterCatalog.Load();
        var counts = new Queue<int>(repository.Count(content.Groups.SelectMany(group => group.Filters).Select(ToCriterion)));
        var groups = content.Groups
            .Select(group => new FilterGroupDto(group.Name, group.IsChoice,
                [.. group.Filters.Select(filter => new FilterCountDto(filter, counts.Dequeue())).ToList().Where(filter => filter.Count > 0)]))
            .ToList();
        return new FilterPanelDto([.. groups.Where(group => group.Filters.Count > 0)], content.Error);
    });

    public Task<MapDetailsDto?> GetAsync(long id) => Task.Run(() => repository.Find(id) is { } map ? ToDetails(map) : null);

    /// <summary>
    /// Écrit la fiche dans son fichier JSON, puis met l'index à jour.
    /// N'écrit rien si le fichier n'est plus celui de <paramref name="expectedVersion"/>, ou s'il est invalide
    /// et que <paramref name="replaceInvalid"/> n'est pas demandé.
    /// </summary>
    public Task<SaveSheetResult> SaveSheetAsync(long id, SheetDto sheet, string? expectedVersion, bool replaceInvalid = false) => Task.Run(() =>
    {
        var map = repository.Find(id) ?? throw new IOException("Cette image n'est plus dans la médiathèque.");
        if (!File.Exists(map.Path))
            throw new IOException("L'image est introuvable : la fiche n'a pas été enregistrée.");

        var current = sheetStore.Read(map.Path);
        if (current.Version != expectedVersion)
            return new SaveSheetResult(SaveSheetOutcome.ChangedOnDisk, current.Version);
        if (current.State == SheetState.Invalid && !replaceInvalid)
            return new SaveSheetResult(SaveSheetOutcome.ExistingInvalid, current.Version);

        sheetStore.Write(map.Path, ToEntity(sheet));

        // Relecture du fichier : l'index reflète ce qui est réellement écrit.
        var written = sheetStore.Read(map.Path);
        repository.Update(new BattleMap
        {
            Id = map.Id,
            Path = map.Path,
            State = written.State,
            SheetError = written.Error,
            SheetVersion = written.Version,
            Sheet = written.Sheet,
        });
        return new SaveSheetResult(SaveSheetOutcome.Saved, written.Version);
    });

    private static MapCriterion ToCriterion(FilterDefinition filter) => filter switch
    {
        TagFilter tags => new TagCriterion(tags.Tags, tags.Excluded),
        EnvironmentFilter environment => new EnvironmentCriterion(environment.Environment),
        MomentFilter moment => new MomentCriterion(moment.Moment),
        _ => throw new ArgumentOutOfRangeException(nameof(filter)),
    };

    private static MapDetailsDto ToDetails(BattleMap map) => new(map.Id, map.Path, Path.GetFileName(map.Path),
        Path.GetDirectoryName(map.Path) ?? "", map.State, map.SheetError, map.SheetVersion,
        map.Sheet is { } sheet
            ? new SheetDto(sheet.Description, sheet.PlaceType, sheet.Environment, sheet.Moment, sheet.Usages, sheet.TacticalAssets, sheet.Tags, sheet.Uncertainties)
            : null);

    private static MapSheet ToEntity(SheetDto sheet) => new()
    {
        Description = sheet.Description,
        PlaceType = sheet.PlaceType,
        Environment = sheet.Environment,
        Moment = sheet.Moment,
        Usages = sheet.Usages,
        TacticalAssets = sheet.TacticalAssets,
        Tags = sheet.Tags,
        Uncertainties = sheet.Uncertainties,
    };
}
