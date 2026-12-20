using System.Data;
using System.Runtime.InteropServices;
using Chift.Exercise.Shared.Contracts;
using Chift.Exercise.Shared.Models;

namespace InvoiceConnector.KeyTests.Support;

/// <summary>Passes calls on to the provided mock (if any), records them, and can fail on request.</summary>
public sealed class TestConnector(ILegacyAccountingConnector? inner = null) : ILegacyAccountingConnector
{
    // The error code the provided mock uses for its random failures.
    public static readonly Func<Exception> TemporaryError = () => new COMException("temporary", unchecked((int)0x80040201));
    public static readonly Func<Exception> UnknownError = () => new COMException("something odd", unchecked((int)0x80004005));
    public static readonly Func<Exception> Rejection = () => new ArgumentException("Customer is blocked.", "invoice");

    private readonly Lock _lock = new();
    private int _running;
    private int _failuresLeft;
    private Func<Exception> _error = TemporaryError;

    public int Calls { get; private set; }
    public int MaxConcurrentCalls { get; private set; }
    public HashSet<(int ThreadId, ApartmentState Apartment)> Threads { get; } = [];
    public bool DatabaseDown { get; set; }

    /// <summary>CreateInvoice waits while this is not set.</summary>
    public ManualResetEventSlim Gate { get; } = new(initialState: true);

    public void FailNextCreates(int times, Func<Exception> error) => (_failuresLeft, _error) = (times, error);

    public int CreateInvoice(LegacyInvoiceWriteModel invoice)
    {
        int call;
        bool fail;
        lock (_lock)
        {
            call = ++Calls;
            fail = _failuresLeft-- > 0;
            MaxConcurrentCalls = Math.Max(MaxConcurrentCalls, ++_running);
            Threads.Add((Environment.CurrentManagedThreadId, Thread.CurrentThread.GetApartmentState()));
        }
        try
        {
            Gate.Wait();
            if (fail) throw _error();
            return inner?.CreateInvoice(invoice) ?? call;
        }
        finally
        {
            lock (_lock) _running--;
        }
    }

    public IDbConnection OpenConnection() =>
        DatabaseDown || inner is null ? throw new IOException("database is down") : inner.OpenConnection();

    public void Dispose() { }
}
