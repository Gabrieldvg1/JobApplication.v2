using System.Runtime.InteropServices;
using InvoiceConnector.Application.Models;
using InvoiceConnector.Infrastructure;
using InvoiceConnector.KeyTests.Support;

namespace InvoiceConnector.KeyTests;

public class StaInvoiceWriterTests
{
    private static readonly NewInvoice Sample = new(null, new DateOnly(2026, 6, 1), [new InvoiceLine("A", 1, 10, 21)]);

    // 7. COM threading: calls that arrive together reach the SDK one at a time, on a single STA thread.
    [Fact]
    public void Parallel_creates_reach_the_SDK_one_at_a_time_on_one_STA_thread()
    {
        using var database = new TestDatabase();
        var connector = new TestConnector(database.Connector);
        var writer = new StaInvoiceWriter(connector);

        // Real threads released at the same moment, so the calls really do collide.
        var results = new Result[50];
        using var startTogether = new Barrier(results.Length);
        var threads = Enumerable.Range(0, results.Length)
            .Select(i => new Thread(() =>
            {
                startTogether.SignalAndWait();
                results[i] = TryCreate(writer);
            }) { IsBackground = true })
            .ToList();
        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        // The provided mock fails at random now and then. Any other error means we broke its threading rules.
        Assert.All(results, r => Assert.True(r.Error is null or COMException, r.Error?.ToString()));
        var ids = results.Where(r => r.Error is null).Select(r => r.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(ids.Count, database.CountInvoices());
        Assert.Equal(results.Length, connector.Calls);
        Assert.Equal(1, connector.MaxConcurrentCalls);
        Assert.Equal(ApartmentState.STA, Assert.Single(connector.Threads).Apartment);
    }

    private record struct Result(int Id, Exception? Error);

    private static Result TryCreate(StaInvoiceWriter writer)
    {
        try { return new Result(writer.Create(Sample), null); }
        catch (Exception ex) { return new Result(0, ex); }
    }
}
