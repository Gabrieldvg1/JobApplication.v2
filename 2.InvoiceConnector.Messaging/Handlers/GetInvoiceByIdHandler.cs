using System.Text.Json;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Services;
using InvoiceConnector.Messaging.Dtos;

namespace InvoiceConnector.Messaging.Handlers;

public class GetInvoiceByIdHandler(InvoiceService service) : IMessageHandler
{
    public string MessageType => "GetInvoiceById";
    public bool IsSafeToRepeat => true;

    public object Handle(string correlationId, JsonElement message)
    {
        var request = message.Deserialize<GetInvoiceByIdRequest>(JsonDefaults.Options)!;
        var invoiceId = request.InvoiceId ?? throw new InvalidRequestException("invoiceId is required.");

        var invoice = service.GetInvoiceById(invoiceId);
        return new GetInvoiceByIdResponse(correlationId, Found: invoice is not null, invoice);
    }
}
