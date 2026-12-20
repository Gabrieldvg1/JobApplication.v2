using System.Text.Json;
using Chift.Exercise.Shared.Contracts;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Messaging.Dtos;
using Microsoft.Extensions.Logging;

namespace InvoiceConnector.Messaging;

/// <summary>
/// Entry point for every queue message: parses it, picks the handler for its type, publishes the
/// response, and decides whether the message is finished or must be delivered again.
/// Never throws, so one bad message cannot stop the queue listener.
/// </summary>
/// <remarks>
/// A message is delivered again only if a new attempt could succeed and cannot do the work twice. The real
/// queue should limit the number of deliveries and move messages that keep failing to a dead-letter queue.
/// </remarks>
public class MessageDispatcher(
    IEnumerable<IMessageHandler> handlers,
    IResponsePublisher publisher,
    ILogger<MessageDispatcher> logger)
{
    private const bool Finished = true;
    private const bool DeliverAgain = false;

    private const int MaxLoggedBodyLength = 200;

    private readonly Dictionary<string, IMessageHandler> _handlers = handlers.ToDictionary(h => h.MessageType);

    /// <returns>true to remove the message from the queue, false to have it delivered again.</returns>
    public bool Dispatch(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return Process(document.RootElement);
        }
        catch (JsonException ex)
        {
            logger.LogError("Discarding message that is not valid JSON: {Reason} Body: {Body}", ex.Message, Truncate(body));
            return Finished;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Discarding message that could not be processed. Body: {Body}", Truncate(body));
            return Finished;
        }
    }

    private bool Process(JsonElement message)
    {
        var correlationId = ReadString(message, "correlationId");
        var type = ReadString(message, "type");

        if (string.IsNullOrWhiteSpace(correlationId))
        {
            logger.LogError("Discarding message of type {Type} without a correlationId", type);
            return Finished;
        }

        var response = GetResponse(type, correlationId, message);
        if (response is null)
            return DeliverAgain;

        var responseJson = JsonSerializer.Serialize(response, JsonDefaults.Options);
        try
        {
            publisher.Publish(correlationId, responseJson);
            return Finished;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not publish the response for {Type} {CorrelationId}; it will be delivered again", type, correlationId);
            return DeliverAgain;
        }
    }

    /// <returns>The response to publish, or null if the message must be delivered again.</returns>
    private object? GetResponse(string? type, string correlationId, JsonElement message)
    {
        if (string.IsNullOrWhiteSpace(type))
        {
            logger.LogWarning("Message {CorrelationId} has no type", correlationId);
            return new ErrorResponse(correlationId, "Message type is required.");
        }

        if (!_handlers.TryGetValue(type, out var handler))
        {
            logger.LogWarning("Message {CorrelationId} has unknown type {Type}", correlationId, type);
            return new ErrorResponse(correlationId, $"Unknown message type: {type}");
        }

        try
        {
            var response = handler.Handle(correlationId, message);
            logger.LogInformation("Handled {Type} {CorrelationId}", type, correlationId);
            return response;
        }
        catch (Exception ex)
        {
            return ResponseForFailure(ex, handler, type, correlationId);
        }
    }

    /// <summary>Decides what a failed handler means for the caller, and logs it.</summary>
    /// <returns>The error response to publish, or null if the message must be delivered again.</returns>
    private ErrorResponse? ResponseForFailure(Exception ex, IMessageHandler handler, string type, string correlationId)
    {
        switch (ex)
        {
            case InvalidRequestException:
                logger.LogWarning("Rejected {Type} {CorrelationId}: {Reason}", type, correlationId, ex.Message);
                return new ErrorResponse(correlationId, ex.Message);

            case JsonException json:
                logger.LogWarning("Rejected {Type} {CorrelationId}: {Reason}", type, correlationId, ex.Message);
                return new ErrorResponse(correlationId, $"Invalid value at {json.Path}");

            case TemporarilyUnavailableException:
                logger.LogWarning(ex, "{Type} {CorrelationId} is not possible right now; it will be delivered again", type, correlationId);
                return null;

            case not null when handler.IsSafeToRepeat:
                logger.LogError(ex, "{Type} {CorrelationId} failed; it will be delivered again", type, correlationId);
                return null;

            default:
                logger.LogError(ex, "{Type} {CorrelationId} failed and may have been carried out, so it is not repeated", type, correlationId);
                return new ErrorResponse(correlationId, "Internal error. The request may or may not have been carried out: check before sending it again.");
        }
    }

    private static string? ReadString(JsonElement message, string propertyName) =>
        message.ValueKind == JsonValueKind.Object
        && message.TryGetProperty(propertyName, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string Truncate(string body) =>
        body.Length <= MaxLoggedBodyLength ? body : body[..MaxLoggedBodyLength] + "...";
}
