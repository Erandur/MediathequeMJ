using Microsoft.Data.Sqlite;

namespace MediathequeMJ.Domain.Persistence;

/// <summary>Ouvre la base SQLite : une connexion par opération.</summary>
public sealed class LibraryDatabase(string databasePath)
{
    // Sans pool, le fichier est libéré dès la fermeture : le dossier de l'application reste déplaçable.
    private readonly string _connectionString = new SqliteConnectionStringBuilder
    {
        DataSource = databasePath,
        ForeignKeys = true,
        Pooling = false,
    }.ToString();

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS folders (
                path TEXT NOT NULL PRIMARY KEY
            );
            CREATE TABLE IF NOT EXISTS maps (
                id INTEGER PRIMARY KEY,
                path TEXT NOT NULL UNIQUE,
                state INTEGER NOT NULL,
                sheet_error TEXT NULL,
                sheet_version TEXT NULL,
                sheet TEXT NULL
            );
            CREATE TABLE IF NOT EXISTS map_tags (
                map_id INTEGER NOT NULL REFERENCES maps(id) ON DELETE CASCADE,
                tag_key TEXT NOT NULL,
                tag TEXT NOT NULL,
                PRIMARY KEY (map_id, tag_key)
            ) WITHOUT ROWID;
            CREATE INDEX IF NOT EXISTS ix_map_tags_key ON map_tags(tag_key);
            CREATE VIRTUAL TABLE IF NOT EXISTS maps_fts USING fts5(
                file_name, content, tokenize = 'unicode61 remove_diacritics 2'
            );
            """;
        command.ExecuteNonQuery();
    }
}
