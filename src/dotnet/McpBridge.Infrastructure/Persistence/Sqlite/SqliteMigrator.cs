using Microsoft.Data.Sqlite;

namespace McpBridge.Infrastructure.Persistence.Sqlite;

/// <summary>Applies embedded forward-only migrations (Migrations/NNNN_*.sql) in order.</summary>
public static class SqliteMigrator
{
    // TODO(B-4): schema_version is ignored and there is no transaction.
    // TODO(C-22): use the asynchronous ADO.NET methods.
    public static void Migrate(string connectionString)
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        var assembly = typeof(SqliteMigrator).Assembly;
        var scripts = assembly.GetManifestResourceNames()
            .Where(n => n.EndsWith(".sql", StringComparison.Ordinal) && n.Contains(".Migrations.", StringComparison.Ordinal))
            .OrderBy(n => n, StringComparer.Ordinal);

        foreach (var name in scripts)
        {
            // Scoped to this loop body, so stream/reader/command are disposed each iteration, not at method exit.
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            using var command = connection.CreateCommand();
            command.CommandText = reader.ReadToEnd();
            command.ExecuteNonQuery();
        }
    }
}
