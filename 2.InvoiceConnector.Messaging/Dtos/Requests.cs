namespace InvoiceConnector.Messaging.Dtos;

public record GetInvoicesRequest(DateOnly? From, DateOnly? To, string? Status);

public record GetInvoiceByIdRequest(int? InvoiceId);

public record CreateInvoiceRequest(int? CustomerId, DateOnly? InvoiceDate, List<CreateInvoiceLine?>? Lines);

public record CreateInvoiceLine(string? Description, decimal? Quantity, decimal? UnitPrice, decimal? VatRate);
