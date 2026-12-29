namespace MediathequeMJ.Application.Filters;

/// <summary>Le fichier de filtres n'est pas conforme ; le message indique la ligne.</summary>
public sealed class FilterFormatException(string message) : Exception(message);

/// <summary>Lit le format de « filtres.txt », décrit dans l'en-tête du fichier lui-même.</summary>
public static class FilterFile
{
    private const string ChoiceMarker = "au choix";
    private const string ExclusionPrefix = "sauf ";

    /// <exception cref="FilterFormatException">Une ligne n'est pas conforme.</exception>
    public static IReadOnlyList<FilterGroup> Parse(string content)
    {
        var groups = new List<(string Name, bool IsChoice, List<FilterDefinition> Filters)>();
        var number = 0;
        foreach (var rawLine in content.Split('\n'))
        {
            number++;
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
                continue;

            if (line.StartsWith('['))
                groups.Add(ParseGroup(line, number));
            else if (groups.Count == 0)
                throw Error(number, "un filtre doit être placé sous un titre de groupe, par exemple « [Lieu] ».");
            else
                groups[^1].Filters.Add(ParseFilter(line, number));
        }

        CheckUnique(groups.Select(group => group.Name), "Le groupe");
        foreach (var group in groups)
            CheckUnique(group.Filters.Select(filter => filter.Name), $"Dans « {group.Name} », le filtre");
        return [.. groups.Select(group => new FilterGroup(group.Name, group.IsChoice, group.Filters))];
    }

    private static (string, bool, List<FilterDefinition>) ParseGroup(string line, int number)
    {
        if (!line.EndsWith(']'))
            throw Error(number, "il manque le crochet fermant « ] ».");

        var parts = line[1..^1].Split('|', 2, StringSplitOptions.TrimEntries);
        if (parts[0].Length == 0)
            throw Error(number, "le groupe n'a pas de nom.");
        if (parts.Length == 2 && !parts[1].Equals(ChoiceMarker, StringComparison.OrdinalIgnoreCase))
            throw Error(number, $"seule la mention « {ChoiceMarker} » est admise après « | ».");
        return (parts[0], parts.Length == 2, []);
    }

    private static TagFilter ParseFilter(string line, int number)
    {
        var parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
        if (parts.Length < 2 || parts[0].Length == 0)
            throw Error(number, "la forme attendue est « Filtre = étiquette, étiquette ».");

        var excluded = parts[1].StartsWith(ExclusionPrefix, StringComparison.OrdinalIgnoreCase);
        var tags = (excluded ? parts[1][ExclusionPrefix.Length..] : parts[1])
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return tags.Length > 0
            ? new TagFilter(parts[0], tags, excluded)
            : throw Error(number, $"le filtre « {parts[0]} » ne contient aucune étiquette.");
    }

    private static void CheckUnique(IEnumerable<string> names, string subject)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (names.FirstOrDefault(name => !known.Add(name)) is { } duplicate)
            throw new FilterFormatException($"{subject} « {duplicate} » est défini deux fois.");
    }

    private static FilterFormatException Error(int line, string message) => new($"Ligne {line} : {message}");
}
