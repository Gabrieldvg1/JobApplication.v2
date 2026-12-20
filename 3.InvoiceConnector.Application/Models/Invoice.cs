namespace InvoiceConnector.Application.Models;

public record Invoice(
    int Id,
    string Number,
    Customer? Customer,
    DateOnly Date,
    string Status,
    decimal TotalExclTax,
    decimal TotalInclTax,
    IReadOnlyList<InvoiceLine> Lines);
