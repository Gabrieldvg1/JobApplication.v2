using System.Text.Json;
using Chift.Exercise.Shared.Contracts;
using InvoiceConnector.Application;
using InvoiceConnector.Application.Services;
using InvoiceConnector.Infrastructure;
using InvoiceConnector.Messaging;
using InvoiceConnector.Messaging.Handlers;
using Microsoft.Extensions.Logging.Abstractions;

namespace InvoiceConnector.KeyTests.Support;

/// <summary>All the real classes connected together, on a temporary database.</summary>
public sealed class TestApp : IResponsePublisher, IDisposable
{
    public TestDatabase Database { get; } = new();
    public TestConnector Connector { get; }
    public MessageDispatcher Dispatcher { get; }

    /// <summary>The JSON of every published response, in order.</summary>
    public List<string> Responses { get; } = [];
    public int PublishFailuresLeft { get; set; }

    public TestApp()
    {
        Connector = new TestConnector(Database.Connector);
        var writer = new RetryingInvoiceWriter(new StaInvoiceWriter(Connector), NullLogger<RetryingInvoiceWriter>.Instance, TimeSpan.FromMilliseconds(1));
        var service = new InvoiceService(new InvoiceReader(Connector), writer, new IdempotencyGuard());
        Dispatcher = new MessageDispatcher(
            [new GetInvoicesHandler(service), new GetInvoiceByIdHandler(service), new CreateInvoiceHandler(service)],
            this, NullLogger<MessageDispatcher>.Instance);
    }

    /// <summary>Delivers the message once and returns its response.</summary>
    public JsonElement Send(string message)
    {
        Dispatcher.Dispatch(message);
        return JsonDocument.Parse(Responses.Last()).RootElement;
    }

    public JsonElement ResponseFor(string correlationId) =>
        Responses.Select(r => JsonDocument.Parse(r).RootElement)
            .Single(r => r.GetProperty("correlationId").GetString() == correlationId);

    void IResponsePublisher.Publish(string correlationId, string responseJson)
    {
        lock (Responses)
        {
            if (PublishFailuresLeft-- > 0)
                throw new IOException("response queue is down");
            Responses.Add(responseJson);
        }
    }

    public void Dispose()
    {
        Connector.Gate.Set();
        Database.Dispose();
    }
}
