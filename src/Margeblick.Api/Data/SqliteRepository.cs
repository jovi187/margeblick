using System.Globalization;
using Margeblick.Core.Models;
using Microsoft.Data.Sqlite;

namespace Margeblick.Api.Data;

/// <summary>Datenzugriff auf SQLite – ausschließlich mit parametrisierten Abfragen.</summary>
public sealed class SqliteRepository
{
    private const string ProjectColumns = "id, name, customer, budget, planned_hours, hourly_rate, created_at";
    private const string EntryColumns = "id, project_id, kind, employee, hours, amount, note, created_at";

    private readonly Database _database;

    public SqliteRepository(Database database)
    {
        _database = database;
    }

    // ------------------------------------------------------------------ Projekte

    public int CountProjects()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM projects;";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public IReadOnlyList<Project> GetAllProjects()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {ProjectColumns} FROM projects ORDER BY created_at DESC, id DESC;";

        using var reader = command.ExecuteReader();
        var projects = new List<Project>();
        while (reader.Read())
        {
            projects.Add(MapProject(reader));
        }

        return projects;
    }

    public Project? GetProject(long id)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {ProjectColumns} FROM projects WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapProject(reader) : null;
    }

    public Project AddProject(Project project)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO projects (name, customer, budget, planned_hours, hourly_rate, created_at)
            VALUES ($name, $customer, $budget, $plannedHours, $hourlyRate, $createdAt);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$name", project.Name);
        command.Parameters.AddWithValue("$customer", (object?)project.Customer ?? DBNull.Value);
        command.Parameters.AddWithValue("$budget", FormatDecimal(project.Budget));
        command.Parameters.AddWithValue("$plannedHours", FormatDecimal(project.PlannedHours));
        command.Parameters.AddWithValue("$hourlyRate", FormatDecimal(project.HourlyRate));
        command.Parameters.AddWithValue("$createdAt", project.CreatedAt.ToString("O", CultureInfo.InvariantCulture));

        project.Id = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
        return project;
    }

    // ------------------------------------------------------------------ Buchungen

    public int CountEntries()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM entries;";
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public IReadOnlyList<CostEntry> GetAllEntries()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {EntryColumns} FROM entries ORDER BY created_at DESC, id DESC;";

        using var reader = command.ExecuteReader();
        var entries = new List<CostEntry>();
        while (reader.Read())
        {
            entries.Add(MapEntry(reader));
        }

        return entries;
    }

    public IReadOnlyList<CostEntry> GetEntries(long projectId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {EntryColumns} FROM entries WHERE project_id = $projectId ORDER BY created_at DESC, id DESC;";
        command.Parameters.AddWithValue("$projectId", projectId);

        using var reader = command.ExecuteReader();
        var entries = new List<CostEntry>();
        while (reader.Read())
        {
            entries.Add(MapEntry(reader));
        }

        return entries;
    }

    public CostEntry? GetEntry(long id)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {EntryColumns} FROM entries WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? MapEntry(reader) : null;
    }

    public CostEntry AddEntry(CostEntry entry)
    {
        using var connection = _database.OpenConnection();
        InsertEntry(connection, null, entry);
        return entry;
    }

    /// <summary>Fügt mehrere Buchungen in einer Transaktion ein – entweder alle oder keine.</summary>
    public IReadOnlyList<CostEntry> AddEntries(IReadOnlyList<CostEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        if (entries.Count == 0)
        {
            return entries;
        }

        using var connection = _database.OpenConnection();
        using var transaction = connection.BeginTransaction();
        foreach (var entry in entries)
        {
            InsertEntry(connection, transaction, entry);
        }

        transaction.Commit();
        return entries;
    }

    private static void InsertEntry(SqliteConnection connection, SqliteTransaction? transaction, CostEntry entry)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO entries (project_id, kind, employee, hours, amount, note, created_at)
            VALUES ($projectId, $kind, $employee, $hours, $amount, $note, $createdAt);
            SELECT last_insert_rowid();
            """;
        command.Parameters.AddWithValue("$projectId", entry.ProjectId);
        command.Parameters.AddWithValue("$kind", entry.Kind.ToString());
        command.Parameters.AddWithValue("$employee", entry.Employee);
        command.Parameters.AddWithValue("$hours", entry.Hours is null ? DBNull.Value : FormatDecimal(entry.Hours.Value));
        command.Parameters.AddWithValue("$amount", FormatDecimal(entry.Amount));
        command.Parameters.AddWithValue("$note", (object?)entry.Note ?? DBNull.Value);
        command.Parameters.AddWithValue("$createdAt", entry.CreatedAt.ToString("O", CultureInfo.InvariantCulture));

        entry.Id = Convert.ToInt64(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    public bool DeleteEntry(long id)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM entries WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        return command.ExecuteNonQuery() > 0;
    }

    // ------------------------------------------------------------------ Demo-Reset

    public void DeleteAllData()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM entries; DELETE FROM projects;";
        command.ExecuteNonQuery();
    }

    // ------------------------------------------------------------------ Mapping

    private static Project MapProject(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        Name = reader.GetString(1),
        Customer = reader.IsDBNull(2) ? null : reader.GetString(2),
        Budget = ParseDecimal(reader.GetString(3)),
        PlannedHours = ParseDecimal(reader.GetString(4)),
        HourlyRate = ParseDecimal(reader.GetString(5)),
        CreatedAt = DateTimeOffset.Parse(reader.GetString(6), CultureInfo.InvariantCulture)
    };

    private static CostEntry MapEntry(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt64(0),
        ProjectId = reader.GetInt64(1),
        Kind = Enum.Parse<CostKind>(reader.GetString(2), ignoreCase: false),
        Employee = reader.GetString(3),
        Hours = reader.IsDBNull(4) ? null : ParseDecimal(reader.GetString(4)),
        Amount = ParseDecimal(reader.GetString(5)),
        Note = reader.IsDBNull(6) ? null : reader.GetString(6),
        CreatedAt = DateTimeOffset.Parse(reader.GetString(7), CultureInfo.InvariantCulture)
    };

    private static string FormatDecimal(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static decimal ParseDecimal(string value) =>
        decimal.Parse(value, NumberStyles.Number, CultureInfo.InvariantCulture);
}
