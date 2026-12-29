using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Domain.Entities;

/// <summary>Contenu d'une fiche descriptive.</summary>
public sealed class MapSheet
{
    public string Description { get; init; } = "";
    public string PlaceType { get; init; } = "";
    public MapEnvironment Environment { get; init; }
    public MapMoment Moment { get; init; }
    public IReadOnlyList<string> Usages { get; init; } = [];
    public IReadOnlyList<string> TacticalAssets { get; init; } = [];
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyList<string> Uncertainties { get; init; } = [];
}
