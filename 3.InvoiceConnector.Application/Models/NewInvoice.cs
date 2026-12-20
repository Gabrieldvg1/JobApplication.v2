namespace InvoiceConnector.Application.Models;

/// <summary>An invoice to be created. The legacy system assigns its id, number, status and totals.</summary>
/// <param name="CustomerId">Null for a cash or walk-in sale.</param>
public record NewInvoice(
    int? CustomerId,
    DateOnly Date,
    IReadOnlyList<InvoiceLine> Lines);
