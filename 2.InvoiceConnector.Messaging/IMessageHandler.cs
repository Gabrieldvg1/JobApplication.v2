using System.Text.Json;

namespace InvoiceConnector.Messaging;

/// <summary>Handles one type of queue message.</summary>
public interface IMessageHandler
{
    /// <summary>The value of the message's "type" field that this handler accepts.</summary>
    string MessageType { get; }

    /// <summary>
    /// Whether the message can simply be handled again after an unexpected error. True for reads;
    /// false if the work may already have been done, so that repeating could do it twice.
    /// </summary>
    bool IsSafeToRepeat { get; }

    /// <summary>
    /// Does the work and returns the response object to publish. May throw:
    /// <see cref="MessageDispatcher"/> decides whether that means an error response or redelivery.
    /// </summary>
    object Handle(string correlationId, JsonElement message);
}
