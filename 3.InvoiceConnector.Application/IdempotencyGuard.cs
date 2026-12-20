using InvoiceConnector.Application.Exceptions;

namespace InvoiceConnector.Application;

/// <summary>
/// Remembers which invoice was created for each request, so that a message delivered twice doesn't
/// create two invoices. Kept in memory only: it is empty again after a restart (see NOTES.md).
/// </summary>
public class IdempotencyGuard(int capacity = 10_000)
{
    private readonly Dictionary<string, Lazy<int>> _entries = [];
    private readonly Queue<(string RequestId, Lazy<int> Entry)> _oldestFirst = new();

    /// <summary>Runs <paramref name="create"/> the first time, and returns that same result for repeated requests.</summary>
    public int GetOrCreate(string requestId, Func<int> create)
    {
        Lazy<int>? entry;
        lock (_entries)
        {
            if (!_entries.TryGetValue(requestId, out entry))
            {
                entry = new Lazy<int>(create);
                _entries.Add(requestId, entry);
                _oldestFirst.Enqueue((requestId, entry));
                if (_oldestFirst.Count > capacity)
                {
                    var oldest = _oldestFirst.Dequeue();
                    Forget(oldest.RequestId, oldest.Entry);
                }
            }
        }

        try
        {
            return entry.Value;
        }
        catch (Exception ex) when (ex is TemporarilyUnavailableException or InvalidRequestException)
        {
            lock (_entries)
                Forget(requestId, entry);
            throw;
        }
    }

    private void Forget(string requestId, Lazy<int> entry)
    {
        if (_entries.TryGetValue(requestId, out var current) && ReferenceEquals(current, entry))
            _entries.Remove(requestId);
    }
}
