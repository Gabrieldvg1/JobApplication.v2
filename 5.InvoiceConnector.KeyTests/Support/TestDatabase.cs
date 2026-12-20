using System.Data.SQLite;
using Chift.Exercise.Mocks;
using Dapper;

namespace InvoiceConnector.KeyTests.Support;

/// <summary>A temporary database, created from db/schema.sql and deleted after the test.</summary>
public sealed class TestDatabase : IDisposable
{
    public string FilePath { get; } = Path.Combine(Path.GetTempPath(), $"chift-test-{Guid.NewGuid():N}.db");

    public MockLegacyAccountingConnector Connector { get; }

    public TestDatabase()
    {
        using (var connection = new SQLiteConnection($"Data Source={FilePath}"))
        {
            connection.Open();
            connection.Execute(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "schema.sql")));
        }
        Connector = new MockLegacyAccountingConnector(FilePath);
    }

    public void Execute(string sql)
    {
        using var connection = Connector.OpenConnection();
        connection.Execute(sql);
    }

    public int CountInvoices()
    {
        using var connection = Connector.OpenConnection();
        return connection.ExecuteScalar<int>("SELECT COUNT(*) FROM INVOICES");
    }

    public void Dispose()
    {
        Connector.Dispose();
        File.Delete(FilePath);
    }
}
