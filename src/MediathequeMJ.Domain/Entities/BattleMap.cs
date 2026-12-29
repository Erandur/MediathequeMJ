using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Domain.Entities;

/// <summary>Image indexée, avec l'état de sa fiche lors de la dernière lecture.</summary>
public sealed class BattleMap
{
    public long Id { get; init; }
    public required string Path { get; init; }
    public SheetState State { get; init; }
    public string? SheetError { get; init; }

    /// <summary>Empreinte du fichier de fiche tel qu'il a été lu : elle révèle une modification faite ailleurs.</summary>
    public string? SheetVersion { get; init; }

    public MapSheet? Sheet { get; init; }
}
