using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Application.Filters;

/// <summary>Filtre proposé dans le panneau.</summary>
public abstract record FilterDefinition(string Name);

/// <summary>Regroupe plusieurs étiquettes : une seule suffit, ou aucune n'est admise si <paramref name="Excluded"/>.</summary>
public sealed record TagFilter(string Name, IReadOnlyList<string> Tags, bool Excluded = false) : FilterDefinition(Name);

public sealed record EnvironmentFilter(string Name, MapEnvironment Environment) : FilterDefinition(Name);

public sealed record MomentFilter(string Name, MapMoment Moment) : FilterDefinition(Name);

/// <param name="IsChoice">Les filtres cochés de ce groupe s'additionnent (OU) au lieu de se cumuler (ET).</param>
public sealed record FilterGroup(string Name, bool IsChoice, IReadOnlyList<FilterDefinition> Filters);

/// <param name="Error">Raison pour laquelle les groupes du fichier manquent ; les autres restent utilisables.</param>
public sealed record FilterCatalogContent(IReadOnlyList<FilterGroup> Groups, string? Error);

public sealed record FilterCountDto(FilterDefinition Filter, int Count);

public sealed record FilterGroupDto(string Name, bool IsChoice, IReadOnlyList<FilterCountDto> Filters);

public sealed record FilterPanelDto(IReadOnlyList<FilterGroupDto> Groups, string? Error);
