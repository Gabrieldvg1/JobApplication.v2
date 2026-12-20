using System.Text.Json;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Models;
using InvoiceConnector.Application.Services;
using InvoiceConnector.Messaging.Dtos;

namespace InvoiceConnector.Messaging.Handlers;

public class CreateInvoiceHandler(InvoiceService invoice) : IMessageHandler
{
    public string MessageType => "CreateInvoice";
    public bool IsSafeToRepeat => false;

    public object Handle(string correlationId, JsonElement message)
    {
        var request = message.Deserialize<CreateInvoiceRequest>(JsonDefaults.Options)!;
        var newInvoice = new NewInvoice(
            request.CustomerId,
            request.InvoiceDate ?? throw Missing("invoiceDate"),
            (request.Lines ?? []).Select(ToInvoiceLine).ToList());

        var invoiceId = invoice.CreateInvoice(correlationId, newInvoice);
        return new CreateInvoiceResponse(correlationId, Success: true, invoiceId);
    }

    private static InvoiceLine ToInvoiceLine(CreateInvoiceLine? line, int index) => new(
        line?.Description ?? throw Missing($"lines[{index}].description"),
        line.Quantity ?? throw Missing($"lines[{index}].quantity"),
        line.UnitPrice ?? throw Missing($"lines[{index}].unitPrice"),
        line.VatRate ?? throw Missing($"lines[{index}].vatRate"));

    private static InvalidRequestException Missing(string field) => new($"{field} is required.");
}
