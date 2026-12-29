using CommunityToolkit.Mvvm.ComponentModel;
using MediathequeMJ.Application.Filters;

namespace MediathequeMJ.Presentation.ViewModels.Options;

/// <summary>Groupe de filtres repliable.</summary>
public partial class FilterGroupViewModel : ObservableObject
{
    private readonly bool _isChoice;

    public FilterGroupViewModel(FilterGroupDto group, FilterGroupViewModel? previous, Action changed)
    {
        Name = group.Name;
        _isChoice = group.IsChoice;
        _isExpanded = previous?.IsExpanded ?? false;
        var selected = previous?.CheckedFilters().Select(filter => filter.Name).ToHashSet(StringComparer.OrdinalIgnoreCase) ?? [];
        Filters =
        [
            .. group.Filters.Select(filter => new FilterOptionViewModel(filter, selected.Contains(filter.Filter.Name), () =>
            {
                OnPropertyChanged(nameof(Header));
                changed();
            })),
        ];
    }

    public string Name { get; }
    public IReadOnlyList<FilterOptionViewModel> Filters { get; }

    /// <summary>Le nombre de filtres cochés reste visible quand le groupe est replié.</summary>
    public string Header => CheckedFilters().Count() is var count and > 0 ? $"{Name} · {count}" : Name;

    [ObservableProperty]
    private bool _isExpanded;

    /// <summary>Une seule condition pour un groupe « au choix », une par filtre coché sinon.</summary>
    public IEnumerable<IReadOnlyCollection<FilterDefinition>> ToConditions()
    {
        FilterDefinition[] selected = [.. CheckedFilters()];
        if (selected.Length == 0)
            return [];
        return _isChoice ? [selected] : selected.Select(filter => new[] { filter });
    }

    private IEnumerable<FilterDefinition> CheckedFilters() => Filters.Where(filter => filter.IsChecked).Select(filter => filter.Filter);
}
