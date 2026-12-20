using System;

namespace Chift.Exercise.Shared.Contracts
{
    /// <summary>
    /// Stands in for an SQS-style queue. Do not modify this interface.
    ///
    /// Calls <paramref name="handler"/> once per message body received. The handler
    /// returns true to acknowledge/delete the message, false to leave it for
    /// redelivery. Listen() blocks the calling thread until the underlying source
    /// is exhausted (in the provided fake implementation) or indefinitely (in a real
    /// queue).
    /// </summary>
    public interface IQueueListener
    {
        void Listen(Func<string, bool> handler);
    }

    /// <summary>
    /// Stands in for wherever a response actually goes in a real queue-driven system -
    /// a response topic, a result table the original caller polls, a webhook callback,
    /// etc. Unlike a synchronous API, there is no return value from handling a queue
    /// message; if a message implies a result (e.g. GetInvoiceById), that result has to
    /// be published somewhere explicitly. Do not modify this interface.
    /// </summary>
    public interface IResponsePublisher
    {
        void Publish(string correlationId, string responseJson);
    }
}
