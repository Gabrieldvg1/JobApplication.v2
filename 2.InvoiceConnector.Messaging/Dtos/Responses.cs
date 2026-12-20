using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Messaging.Dtos;

public record GetInvoicesResponse(string CorrelationId, IReadOnlyList<Invoice> Invoices);

public record GetInvoiceByIdResponse(string CorrelationId, bool Found, Invoice? Invoice);

public record CreateInvoiceResponse(string CorrelationId, bool Success, int InvoiceId);
