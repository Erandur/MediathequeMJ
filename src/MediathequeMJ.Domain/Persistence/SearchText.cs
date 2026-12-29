using System.Globalization;
using System.Text;

namespace MediathequeMJ.Domain.Persistence;

/// <summary>Prépare les textes pour FTS5, de la même façon à l'indexation et à la recherche.</summary>
public static class SearchText
{
    /// <summary>FTS5 ignore les accents mais pas les ligatures : sans ceci, « coeur » ne trouverait pas « cœur ».</summary>
    public static string Normalize(string text) => text.Normalize(NormalizationForm.FormC)
        .Replace("œ", "oe").Replace("Œ", "OE").Replace("æ", "ae").Replace("Æ", "AE");

    /// <summary>
    /// Transforme une saisie libre en requête FTS5 : tous les mots sont exigés, chacun comme début de mot.
    /// Chaque mot est mis entre guillemets, donc aucune saisie ne peut provoquer d'erreur de syntaxe.
    /// Renvoie <c>null</c> si la saisie ne contient aucun mot.
    /// </summary>
    public static string? ToFtsQuery(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return null;

        var words = new StringBuilder();
        foreach (var character in Normalize(input))
            words.Append(IsWordCharacter(character) ? character : ' ');

        var terms = words.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(word => $"\"{word}\"*");
        var query = string.Join(' ', terms);
        return query.Length == 0 ? null : query;
    }

    private static bool IsWordCharacter(char character) =>
        char.IsLetter(character) || char.IsNumber(character)
        || char.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark;
}
