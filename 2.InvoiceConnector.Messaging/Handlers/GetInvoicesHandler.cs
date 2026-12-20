using System.Text.Json;
using InvoiceConnector.Application.Services;
using InvoiceConnector.Messaging.Dtos;

namespace InvoiceConnector.Messaging.Handlers;

public class GetInvoicesHandler(InvoiceService service) : IMessageHandler
{
    public string MessageType => "GetInvoices";
    public bool IsSafeToRepeat => true;

    public object Handle(string correlationId, JsonElement message)
    {
        var request = message.Deserialize<GetInvoicesRequest>(JsonDefaults.Options)!;

        var invoices = service.GetInvoices(request.From, request.To, request.Status);
        return new GetInvoicesResponse(correlationId, invoices);
    }
}
