using Microsoft.Data.SqlClient;

namespace InventarioDb.Tests.Infrastructure;

/// <summary>Runs .sql files batch by batch (split on GO) with Microsoft.Data.SqlClient.</summary>
public static class SqlScriptRunner
{
    /// <summary>The .sql files of a folder in the order they must run (ordinal by file name).</summary>
    public static IReadOnlyList<string> OrderedFiles(string folder) =>
        Directory.Exists(folder)
            ? Directory.GetFiles(folder, "*.sql").OrderBy(Path.GetFileName, StringComparer.Ordinal).ToList()
            : [];

    public static async Task RunFolderAsync(string connectionString, string folder)
    {
        foreach (var file in OrderedFiles(folder))
        {
            await RunFileAsync(connectionString, file);
        }
    }

    /// <summary>
    /// Runs one file on a fresh connection, so a <c>USE</c> inside a script never leaks into the next.
    /// Errors are rethrown with the file name and batch number.
    /// </summary>
    public static async Task RunFileAsync(string connectionString, string file)
    {
        var script = await File.ReadAllTextAsync(file);
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var batches = SqlBatchSplitter.Split(script);
        for (var i = 0; i < batches.Count; i++)
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The SQL comes from the repository's own scripts.
            command.CommandText = batches[i];
#pragma warning restore CA2100
            command.CommandTimeout = 120;
            try
            {
                await command.ExecuteNonQueryAsync();
            }
            catch (SqlException ex)
            {
                throw new InvalidOperationException(
                    $"{Path.GetFileName(file)}, batch {i + 1}: {ex.Message}", ex);
            }
        }
    }
}
