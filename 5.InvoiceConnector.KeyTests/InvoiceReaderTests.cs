using InvoiceConnector.Infrastructure;
using InvoiceConnector.KeyTests.Support;

namespace InvoiceConnector.KeyTests;

public sealed class InvoiceReaderTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly InvoiceReader _reader;

    public InvoiceReaderTests()
    {
        _reader = new InvoiceReader(_database.Connector);
        _database.Execute("""
            INSERT INTO INVOICES VALUES (1, 'NORMAL',       NULL, '2026-03-15 00:00:00', 'POSTED',    0, 0);
            INSERT INTO INVOICES VALUES (2, 'DRAFT',        NULL, '2026-06-02 00:00:00', 'DRAFT',     0, 0);
            INSERT INTO INVOICES VALUES (3, 'LAST-SECOND',  NULL, '2026-06-30 23:59:59', 'POSTED',    0, 0);
            INSERT INTO INVOICES VALUES (4, 'NEXT-DAY',     NULL, '2026-07-01 00:00:00', 'POSTED',    0, 0);
            INSERT INTO INVOICES VALUES (5, 'DAY-BEFORE',   NULL, '2025-12-31 23:59:59', 'CANCELLED', 0, 0);
            INSERT INTO INVOICES VALUES (6, 'FIRST-MOMENT', NULL, '2026-01-01 00:00:00', 'POSTED',    0, 0);
            """);
    }

    public void Dispose() => _database.Dispose();

    // 9. Filters: dates include the whole day (up to 23:59:59), results come oldest first.
    [Theory]
    [InlineData("2026-01-01", "2026-06-30", "POSTED", new[] { 6, 1, 3 })]
    [InlineData("2026-06-30", "2026-06-30", null, new[] { 3 })] // the whole day, up to 23:59:59
    [InlineData(null, null, "DRAFT", new[] { 2 })]
    public void GetMany_applies_the_filters(string? from, string? to, string? status, int[] expectedIds)
    {
        var invoices = _reader.GetMany(ToDate(from), ToDate(to), status);
        Assert.Equal(expectedIds, invoices.Select(i => i.Id));
    }

    private static DateOnly? ToDate(string? text) => text is null ? null : DateOnly.ParseExact(text, "yyyy-MM-dd");
}
