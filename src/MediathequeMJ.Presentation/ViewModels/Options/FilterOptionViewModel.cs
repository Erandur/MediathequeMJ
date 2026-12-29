using CommunityToolkit.Mvvm.ComponentModel;
using MediathequeMJ.Application.Filters;

namespace MediathequeMJ.Presentation.ViewModels.Options;

/// <summary>Filtre à cocher.</summary>
public partial class FilterOptionViewModel(FilterCountDto filter, bool isChecked, Action changed) : ObservableObject
{
    public FilterDefinition Filter { get; } = filter.Filter;
    public string Label { get; } = $"{filter.Filter.Name} ({filter.Count})";

    /// <summary>Étiquettes réunies par le filtre, pour savoir ce qu'il trouve.</summary>
    public string? Details { get; } = filter.Filter is TagFilter tags
        ? (tags.Excluded ? "Sans : " : "") + string.Join(", ", tags.Tags)
        : null;

    [ObservableProperty]
    private bool _isChecked = isChecked;

    partial void OnIsCheckedChanged(bool value) => changed();
}
