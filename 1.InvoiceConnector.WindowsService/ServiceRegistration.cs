using Chift.Exercise.Mocks;
using Chift.Exercise.Shared.Contracts;
using InvoiceConnector.Application;
using InvoiceConnector.Application.Abstractions;
using InvoiceConnector.Application.Services;
using InvoiceConnector.Infrastructure;
using InvoiceConnector.Messaging;
using InvoiceConnector.Messaging.Handlers;

namespace InvoiceConnector.WindowsService;

/// <summary>Connects all the parts. Everything exists once, for as long as the service runs.</summary>
public static class ServiceRegistration
{
    public static void AddInvoiceConnector(this IServiceCollection services)
    {
        services.AddSingleton<ILegacyAccountingConnector>(provider => new MockLegacyAccountingConnector(GetDatabasePath(provider)));
        services.AddSingleton(_ => new FakeQueueListener());
        services.AddSingleton<IQueueListener>(provider => provider.GetRequiredService<FakeQueueListener>());
        services.AddSingleton<IResponsePublisher>(provider => provider.GetRequiredService<FakeQueueListener>());

        services.AddSingleton<IInvoiceReader, InvoiceReader>();
        services.AddSingleton<IInvoiceWriter>(provider => new RetryingInvoiceWriter(
            new StaInvoiceWriter(provider.GetRequiredService<ILegacyAccountingConnector>()),
            provider.GetRequiredService<ILogger<RetryingInvoiceWriter>>()));

        services.AddSingleton<IdempotencyGuard>();
        services.AddSingleton<InvoiceService>();

        services.AddSingleton<IMessageHandler, GetInvoicesHandler>();
        services.AddSingleton<IMessageHandler, GetInvoiceByIdHandler>();
        services.AddSingleton<IMessageHandler, CreateInvoiceHandler>();
        services.AddSingleton<MessageDispatcher>();

        services.AddHostedService<QueueWorker>();
    }

    private static string GetDatabasePath(IServiceProvider provider)
    {
        const string setting = "Connector:DatabasePath";
        var configured = provider.GetRequiredService<IConfiguration>()[setting];
        if (string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException($"{setting} is not configured.");

        var path = Path.GetFullPath(configured, provider.GetRequiredService<IHostEnvironment>().ContentRootPath);

        if (!File.Exists(path))
            throw new FileNotFoundException($"The accounting database does not exist: {path} (setting {setting}).");
        return path;
    }
}
