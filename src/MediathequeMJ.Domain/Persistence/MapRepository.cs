using System.Text;
using System.Text.Json;
using MediathequeMJ.Domain.Entities;
using MediathequeMJ.Domain.Enums;
using Microsoft.Data.Sqlite;

namespace MediathequeMJ.Domain.Persistence;

/// <summary>Critères de recherche. Les conditions se cumulent (ET) ; dans une condition, un seul critère suffit (OU).</summary>
public sealed record MapQuery(string? Text, IReadOnlyCollection<IReadOnlyCollection<MapCriterion>> Conditions, bool WithoutValidSheet);

/// <summary>Critère portant sur le contenu d'une fiche valide.</summary>
public abstract record MapCriterion;

/// <summary>Au moins une des étiquettes, ou aucune si <paramref name="Excluded"/>.</summary>
public sealed record TagCriterion(IReadOnlyCollection<string> Tags, bool Excluded = false) : MapCriterion;

public sealed record EnvironmentCriterion(MapEnvironment Environment) : MapCriterion;

public sealed record MomentCriterion(MapMoment Moment) : MapCriterion;

/// <summary>Index des images et des fiches. Les fichiers JSON restent la source de vérité.</summary>
public sealed class MapRepository(LibraryDatabase database)
{
    public IReadOnlyList<string> GetFolders()
    {
        using var connection = database.Open();
        return ReadFolders(connection, null);
    }

    public void AddFolders(IEnumerable<string> folders)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var known = ReadFolders(connection, transaction).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders.Where(known.Add))
            Execute(connection, transaction, "INSERT INTO folders(path) VALUES ($path)", ("$path", folder));
        transaction.Commit();
    }

    /// <summary>Oublie un dossier et ses images, sauf celles qu'un autre dossier choisi contient aussi.</summary>
    public void RemoveFolder(string folder)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, transaction, "DELETE FROM folders WHERE path = $path", ("$path", folder));
        var remaining = ReadFolders(connection, transaction);
        foreach (var known in ReadKnownMaps(connection, transaction).Values)
        {
            if (!remaining.Any(root => PathScope.Contains(root, known.Path)))
                Delete(connection, transaction, known.Id);
        }
        transaction.Commit();
    }

    /// <summary>
    /// Aligne l'index sur le résultat d'un scan, en une seule transaction.
    /// <paramref name="keepUnseen"/> indique les images non vues à conserver (dossier inaccessible).
    /// </summary>
    public void Synchronize(IReadOnlyCollection<BattleMap> scanned, Func<string, bool> keepUnseen)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        var unseen = ReadKnownMaps(connection, transaction);

        foreach (var map in scanned)
        {
            if (!unseen.Remove(map.Path, out var known))
                Save(connection, transaction, map, null);
            else if (known.Path != map.Path || known.Version != map.SheetVersion || known.State != map.State || known.Error != map.SheetError)
                Save(connection, transaction, map, known.Id);
        }

        foreach (var known in unseen.Values.Where(known => !keepUnseen(known.Path)))
            Delete(connection, transaction, known.Id);
        transaction.Commit();
    }

    /// <summary>Met à jour l'entrée d'une image déjà indexée.</summary>
    public void Update(BattleMap map)
    {
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        Save(connection, transaction, map, map.Id);
        transaction.Commit();
    }

    public BattleMap? Find(long id)
    {
        using var connection = database.Open();
        using var command = Create(connection, null,
            "SELECT id, path, state, sheet_error, sheet_version, sheet FROM maps WHERE id = $id", ("$id", id));
        using var reader = command.ExecuteReader();
        if (!reader.Read())
            return null;

        return new BattleMap
        {
            Id = reader.GetInt64(0),
            Path = reader.GetString(1),
            State = (SheetState)reader.GetInt32(2),
            SheetError = reader.IsDBNull(3) ? null : reader.GetString(3),
            SheetVersion = reader.IsDBNull(4) ? null : reader.GetString(4),
            Sheet = reader.IsDBNull(5) ? null : JsonSerializer.Deserialize<MapSheet>(reader.GetString(5)),
        };
    }

    /// <summary>Renvoie les images trouvées, sans le contenu de leur fiche.</summary>
    public IReadOnlyList<BattleMap> Search(MapQuery query)
    {
        using var connection = database.Open();
        using var command = connection.CreateCommand();
        var sql = new StringBuilder("SELECT id, path, state FROM maps WHERE 1 = 1");

        if (SearchText.ToFtsQuery(query.Text) is { } ftsQuery)
        {
            sql.Append(" AND id IN (SELECT rowid FROM maps_fts WHERE maps_fts MATCH $text)");
            command.Parameters.AddWithValue("$text", ftsQuery);
        }

        if (query.WithoutValidSheet)
            sql.Append($" AND state <> {(int)SheetState.Valid}");

        foreach (var condition in query.Conditions.Where(condition => condition.Count > 0))
            sql.Append($" AND ({string.Join(" OR ", condition.Select(criterion => ToSql(criterion, command)))})");

        command.CommandText = sql.ToString();
        var maps = new List<BattleMap>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
            maps.Add(new BattleMap { Id = reader.GetInt64(0), Path = reader.GetString(1), State = (SheetState)reader.GetInt32(2) });
        return maps;
    }

    /// <summary>Nombre d'images répondant à chaque critère, dans le même ordre.</summary>
    public IReadOnlyList<int> Count(IEnumerable<MapCriterion> criteria)
    {
        using var connection = database.Open();
        var counts = new List<int>();
        foreach (var criterion in criteria)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT(*) FROM maps WHERE {ToSql(criterion, command)}";
            counts.Add(Convert.ToInt32(command.ExecuteScalar()));
        }
        return counts;
    }

    /// <summary>Traduit un critère en SQL ; les valeurs passent par des paramètres ajoutés à <paramref name="command"/>.</summary>
    private static string ToSql(MapCriterion criterion, SqliteCommand command)
    {
        return criterion switch
        {
            // Sans fiche valide, on ne sait rien de l'image : elle ne répond pas non plus à une exclusion.
            TagCriterion { Excluded: true } tags => $"(state = {(int)SheetState.Valid} AND id NOT IN {TaggedMaps(tags)})",
            TagCriterion tags => $"id IN {TaggedMaps(tags)}",
            EnvironmentCriterion environment => SheetValue(nameof(MapSheet.Environment), (int)environment.Environment),
            MomentCriterion moment => SheetValue(nameof(MapSheet.Moment), (int)moment.Moment),
            _ => throw new ArgumentOutOfRangeException(nameof(criterion)),
        };

        string TaggedMaps(TagCriterion tags) =>
            $"(SELECT map_id FROM map_tags WHERE tag_key IN ({string.Join(", ", tags.Tags.Select(ToTagKey).Distinct().Select(Parameter))}))";

        string Parameter(string value)
        {
            var name = $"$c{command.Parameters.Count}";
            command.Parameters.AddWithValue(name, value);
            return name;
        }

        static string SheetValue(string property, int value) => $"json_extract(sheet, '$.{property}') = {value}";
    }

    private static void Save(SqliteConnection connection, SqliteTransaction transaction, BattleMap map, long? existingId)
    {
        using var command = Create(connection, transaction, existingId is null
                ? "INSERT INTO maps(path, state, sheet_error, sheet_version, sheet) VALUES ($path, $state, $error, $version, $sheet) RETURNING id"
                : "UPDATE maps SET path = $path, state = $state, sheet_error = $error, sheet_version = $version, sheet = $sheet WHERE id = $id RETURNING id",
            ("$path", map.Path), ("$state", (int)map.State), ("$error", map.SheetError), ("$version", map.SheetVersion),
            ("$sheet", map.Sheet is null ? null : JsonSerializer.Serialize(map.Sheet)), ("$id", existingId));

        // Aucune ligne : l'image a été retirée de l'index entre-temps, il n'y a rien à mettre à jour.
        if (command.ExecuteScalar() is not long id)
            return;

        Execute(connection, transaction, "DELETE FROM map_tags WHERE map_id = $id", ("$id", id));
        Execute(connection, transaction, "DELETE FROM maps_fts WHERE rowid = $id", ("$id", id));
        Execute(connection, transaction, "INSERT INTO maps_fts(rowid, file_name, content) VALUES ($id, $name, $content)",
            ("$id", id), ("$name", SearchText.Normalize(Path.GetFileName(map.Path))), ("$content", SearchText.Normalize(ToContent(map.Sheet))));

        foreach (var tag in map.Sheet?.Tags.Where(tag => !string.IsNullOrWhiteSpace(tag)).DistinctBy(ToTagKey) ?? [])
        {
            Execute(connection, transaction, "INSERT INTO map_tags(map_id, tag_key, tag) VALUES ($id, $key, $tag)",
                ("$id", id), ("$key", ToTagKey(tag)), ("$tag", tag.Trim()));
        }
    }

    private static void Delete(SqliteConnection connection, SqliteTransaction transaction, long id)
    {
        Execute(connection, transaction, "DELETE FROM maps_fts WHERE rowid = $id", ("$id", id));
        Execute(connection, transaction, "DELETE FROM maps WHERE id = $id", ("$id", id));
    }

    private static string ToContent(MapSheet? sheet) => sheet is null
        ? ""
        : string.Join('\n', (string[])
        [
            sheet.Description, sheet.PlaceType, sheet.Environment.ToLabel(), sheet.Moment.ToLabel(),
            .. sheet.Usages, .. sheet.TacticalAssets, .. sheet.Tags, .. sheet.Uncertainties,
        ]);

    private static string ToTagKey(string tag) => tag.Trim().Normalize(NormalizationForm.FormC).ToLowerInvariant();

    private static List<string> ReadFolders(SqliteConnection connection, SqliteTransaction? transaction)
    {
        using var command = Create(connection, transaction, "SELECT path FROM folders ORDER BY path");
        using var reader = command.ExecuteReader();
        var folders = new List<string>();
        while (reader.Read())
            folders.Add(reader.GetString(0));
        return folders;
    }

    private static Dictionary<string, KnownMap> ReadKnownMaps(SqliteConnection connection, SqliteTransaction transaction)
    {
        using var command = Create(connection, transaction, "SELECT id, path, state, sheet_error, sheet_version FROM maps");
        using var reader = command.ExecuteReader();
        var maps = new Dictionary<string, KnownMap>(StringComparer.OrdinalIgnoreCase);
        while (reader.Read())
        {
            var path = reader.GetString(1);
            maps[path] = new KnownMap(reader.GetInt64(0), path, (SheetState)reader.GetInt32(2),
                reader.IsDBNull(3) ? null : reader.GetString(3), reader.IsDBNull(4) ? null : reader.GetString(4));
        }
        return maps;
    }

    private static void Execute(SqliteConnection connection, SqliteTransaction transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        using var command = Create(connection, transaction, sql, parameters);
        command.ExecuteNonQuery();
    }

    private static SqliteCommand Create(SqliteConnection connection, SqliteTransaction? transaction, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }

    private sealed record KnownMap(long Id, string Path, SheetState State, string? Error, string? Version);
}
