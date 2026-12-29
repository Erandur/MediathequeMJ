using System.Text;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Application.Filters;

/// <summary>
/// Filtres du panneau : l'environnement et le moment, puis les groupes du fichier modifiable par l'utilisateur.
/// Le fichier est relu à chaque appel, afin qu'« Actualiser » suffise après une modification.
/// </summary>
public sealed class FilterCatalog(string filePath)
{
    private static readonly IReadOnlyList<FilterGroup> SheetGroups =
    [
        new("Environnement", true, [.. new[] { MapEnvironment.Interior, MapEnvironment.Exterior, MapEnvironment.Mixed }
            .Select(value => new EnvironmentFilter(Capitalize(value.ToLabel()), value))]),
        new("Moment", true, [.. new[] { MapMoment.Day, MapMoment.Night }
            .Select(value => new MomentFilter(Capitalize(value.ToLabel()), value))]),
    ];

    public FilterCatalogContent Load()
    {
        try
        {
            if (!File.Exists(filePath))
                File.WriteAllText(filePath, ReadDefault(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

            return new FilterCatalogContent([.. SheetGroups, .. FilterFile.Parse(File.ReadAllText(filePath))], null);
        }
        catch (Exception exception) when (exception is FilterFormatException or IOException or UnauthorizedAccessException)
        {
            return new FilterCatalogContent(SheetGroups, $"« {Path.GetFileName(filePath)} » n'a pas pu être lu. {exception.Message}");
        }
    }

    public static string ReadDefault()
    {
        using var stream = typeof(FilterCatalog).Assembly.GetManifestResourceStream("filtres.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().ReplaceLineEndings();
    }

    private static string Capitalize(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}
