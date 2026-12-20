using Chift.Exercise.Shared.Contracts;
using InvoiceConnector.Messaging;

namespace InvoiceConnector.WindowsService;

/// <summary>Listens to the queue for as long as the service runs.</summary>
public class QueueWorker(
    IQueueListener queue,
    MessageDispatcher dispatcher,
    ILogger<QueueWorker> logger,
    TimeSpan? reconnectDelay = null) : BackgroundService
{
    private readonly TimeSpan _reconnectDelay = reconnectDelay ?? TimeSpan.FromSeconds(10);

    private readonly Lock _processing = new();

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                try
                {
                    logger.LogInformation("Listening to the queue");
                    await ListenOnOwnThread(cancellationToken).WaitAsync(cancellationToken);

                    logger.LogInformation("The queue has no more messages. The service stays running until it is stopped");
                    await Task.Delay(Timeout.Infinite, cancellationToken);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    logger.LogError(ex, "Listening to the queue failed. Trying again in {Delay}", _reconnectDelay);
                    await Task.Delay(_reconnectDelay, cancellationToken);
                }
            }
        }
        finally
        {
            lock (_processing) { }
            logger.LogInformation("Stopped listening to the queue");
        }
    }

    private Task ListenOnOwnThread(CancellationToken cancellationToken) => Task.Factory.StartNew(
        () => queue.Listen(message => Process(message, cancellationToken)),
        CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private bool Process(string message, CancellationToken cancellationToken)
    {
        lock (_processing)
        {
            return !cancellationToken.IsCancellationRequested && dispatcher.Dispatch(message);
        }
    }
}
