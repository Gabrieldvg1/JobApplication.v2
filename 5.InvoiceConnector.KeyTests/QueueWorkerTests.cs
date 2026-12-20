using System.Collections.Concurrent;
using Chift.Exercise.Shared.Contracts;
using InvoiceConnector.KeyTests.Support;
using InvoiceConnector.WindowsService;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceConnector.KeyTests;

public sealed class QueueWorkerTests : IDisposable
{
    private const string Create = """{ "type": "CreateInvoice", "correlationId": "m", "invoiceDate": "2026-06-01", "lines": [{ "description": "A", "quantity": 1, "unitPrice": 10, "vatRate": 21 }] }""";

    private readonly TestApp _app = new();
    private readonly TestQueue _queue = new();
    private readonly QueueWorker _worker;

    public QueueWorkerTests() => _worker = new QueueWorker(_queue,
                                                            _app.Dispatcher,
                                                            NullLogger<QueueWorker>.Instance,
                                                            reconnectDelay: TimeSpan.FromMilliseconds(1));

    public void Dispose()
    {
        _queue.Messages.CompleteAdding();
        _worker.Dispose();
        _app.Dispose();
    }

    // 8. Graceful shutdown: the message in progress is finished, the next one stays in the queue.
    [Fact]
    public async Task Stopping_finishes_the_message_in_progress_and_leaves_the_next_one_in_the_queue()
    {
        _app.Connector.Gate.Reset(); // the SDK is busy
        _queue.Messages.Add(Create);
        _queue.Messages.Add(Create.Replace("\"m\"", "\"next\""));
        await _worker.StartAsync(default);
        Wait.Until(() => _app.Connector.Calls == 1);

        var stopping = _worker.StopAsync(default);
        await Task.Delay(100);
        Assert.False(stopping.IsCompleted); // still waiting for the SDK

        _app.Connector.Gate.Set();
        await stopping.WaitAsync(Wait.Limit);
        Wait.Until(() => _queue.Answers.Count == 2);

        Assert.Equal([true, false], _queue.Answers); // first removed, second delivered again
        Assert.Equal(1, _app.Database.CountInvoices());
        Assert.Single(_app.Responses);
    }

    // Like a real queue: waits for new messages, until CompleteAdding is called.
    private class TestQueue : IQueueListener
    {
        public BlockingCollection<string> Messages { get; } = [];
        public ConcurrentQueue<bool> Answers { get; } = [];

        public void Listen(Func<string, bool> handler)
        {
            foreach (var message in Messages.GetConsumingEnumerable())
                Answers.Enqueue(handler(message));
        }
    }
}
