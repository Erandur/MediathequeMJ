using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;

namespace MediathequeMJ.Application.Sheets;

/// <summary>Convertit une fiche depuis et vers le format « .fiche.json ».</summary>
public static class SheetSerializer
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    // Encodeur souple : les accents restent lisibles dans le fichier. Il n'est déconseillé que pour du HTML.
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Un champ absent est toléré ; un mauvais type ou une valeur hors liste ne l'est pas.</summary>
    /// <exception cref="SheetFormatException">La fiche n'est pas conforme.</exception>
    public static MapSheet Parse(byte[] content)
    {
        var root = ParseRoot(content);
        try
        {
            return new MapSheet
            {
                Description = ReadText(root, "description"),
                PlaceType = ReadText(root, "typeLieu"),
                Environment = ReadChoice(root, "environnement", Enum.GetValues<MapEnvironment>(), value => value.ToLabel()),
                Moment = ReadChoice(root, "moment", Enum.GetValues<MapMoment>(), value => value.ToLabel()),
                Usages = ReadList(root, "usages"),
                TacticalAssets = ReadList(root, "atoutsTactiques"),
                Tags = ReadList(root, "etiquettes"),
                Uncertainties = ReadList(root, "incertitudes"),
            };
        }
        catch (InvalidOperationException)
        {
            // Séquence d'échappement Unicode incomplète, détectée seulement à la lecture du texte.
            throw new SheetFormatException("un texte contient un caractère invalide.");
        }
    }

    /// <summary>
    /// Produit le contenu du fichier. Les champs inconnus de <paramref name="existing"/> et l'ordre des champs sont
    /// conservés ; un contenu existant invalide est entièrement remplacé.
    /// </summary>
    public static byte[] Serialize(MapSheet sheet, byte[]? existing = null)
    {
        var root = new JsonObject();
        if (existing is not null)
        {
            try
            {
                root = ParseRoot(existing);
            }
            catch (SheetFormatException)
            {
                // Contenu irrécupérable : on repart d'un objet vide.
            }
        }

        root["description"] = sheet.Description;
        root["typeLieu"] = sheet.PlaceType;
        root["environnement"] = sheet.Environment.ToLabel();
        root["moment"] = sheet.Moment.ToLabel();
        root["usages"] = ToArray(sheet.Usages);
        root["atoutsTactiques"] = ToArray(sheet.TacticalAssets);
        root["etiquettes"] = ToArray(sheet.Tags);
        root["incertitudes"] = ToArray(sheet.Uncertainties);
        return StrictUtf8.GetBytes(root.ToJsonString(WriteOptions));
    }

    private static JsonObject ParseRoot(byte[] content)
    {
        try
        {
            var text = StrictUtf8.GetString(content).TrimStart('\uFEFF');
            if (string.IsNullOrWhiteSpace(text))
                throw new SheetFormatException("le fichier est vide.");

            return JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) as JsonObject
                ?? throw new SheetFormatException("le contenu doit être un objet JSON.");
        }
        catch (DecoderFallbackException)
        {
            throw new SheetFormatException("le fichier n'est pas encodé en UTF-8.");
        }
        catch (JsonException exception)
        {
            throw new SheetFormatException(exception.LineNumber is { } line
                ? $"JSON incorrect, vers la ligne {line + 1}."
                : "JSON incorrect.");
        }
    }

    private static string ReadText(JsonObject root, string name) => root[name] switch
    {
        null => "",
        JsonValue value when value.TryGetValue<string>(out var text) => text,
        _ => throw new SheetFormatException($"le champ « {name} » doit être un texte."),
    };

    private static IReadOnlyList<string> ReadList(JsonObject root, string name)
    {
        if (root[name] is not { } node)
            return [];
        if (node is not JsonArray array)
            throw new SheetFormatException($"le champ « {name} » doit être une liste de textes.");

        return [.. array.Select(item => item is JsonValue value && value.TryGetValue<string>(out var text)
            ? text
            : throw new SheetFormatException($"le champ « {name} » ne doit contenir que des textes."))];
    }

    private static T ReadChoice<T>(JsonObject root, string name, T[] choices, Func<T, string> toLabel) where T : struct, Enum
    {
        if (root[name] is null)
            return default;

        var text = ReadText(root, name);
        var label = text.Trim().Normalize(NormalizationForm.FormC);
        foreach (var choice in choices)
        {
            if (string.Equals(toLabel(choice), label, StringComparison.OrdinalIgnoreCase))
                return choice;
        }
        throw new SheetFormatException(
            $"valeur « {text} » inconnue pour « {name} » (attendu : {string.Join(", ", choices.Select(toLabel))}).");
    }

    private static JsonArray ToArray(IEnumerable<string> values) => new([.. values.Select(value => (JsonNode?)JsonValue.Create(value))]);
}
