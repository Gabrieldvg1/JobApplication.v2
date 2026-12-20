#:package Microsoft.Data.Sqlite@10.0.15

using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;

var folder = ScriptFolder();
var database = Path.GetFullPath(Path.Combine(folder, "..", "data", "accounting.db"));

Directory.CreateDirectory(Path.GetDirectoryName(database)!);
File.Delete(database);

using (var connection = new SqliteConnection($"Data Source={database};Pooling=False"))
{
    connection.Open();
    using var transaction = connection.BeginTransaction();
    using var command = connection.CreateCommand();
    command.Transaction = transaction;
    command.CommandText = File.ReadAllText(Path.Combine(folder, "schema.sql")) + File.ReadAllText(Path.Combine(folder, "seed.sql"));
    command.ExecuteNonQuery();
    transaction.Commit();
}

Console.WriteLine($"Database reset: {database}");

static string ScriptFolder([CallerFilePath] string path = "") => Path.GetDirectoryName(path)!;
