namespace InvoiceConnector.Application.Models;

public record InvoiceLine(
    string Description,
    decimal Quantity,
    decimal UnitPrice,
    decimal VatRate);
