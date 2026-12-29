using Microsoft.Data.Sqlite;

namespace Margeblick.Api.Data;

/// <summary>Öffnet SQLite-Verbindungen und legt das Schema beim Start an.</summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        DatabasePath = fullPath;
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            ForeignKeys = true
        }.ToString();
    }

    public string DatabasePath { get; }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    /// <summary>Legt Tabellen und Index an, falls sie noch nicht existieren (idempotent).</summary>
    public void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS projects (
                id            INTEGER PRIMARY KEY AUTOINCREMENT,
                name          TEXT NOT NULL,
                customer      TEXT NULL,
                budget        TEXT NOT NULL,
                planned_hours TEXT NOT NULL,
                hourly_rate   TEXT NOT NULL,
                created_at    TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS entries (
                id         INTEGER PRIMARY KEY AUTOINCREMENT,
                project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
                kind       TEXT NOT NULL CHECK (kind IN ('Time', 'Material')),
                employee   TEXT NOT NULL,
                hours      TEXT NULL,
                amount     TEXT NOT NULL,
                note       TEXT NULL,
                created_at TEXT NOT NULL
            );

            CREATE INDEX IF NOT EXISTS ix_entries_project ON entries(project_id);
            """;
        command.ExecuteNonQuery();
    }
}
