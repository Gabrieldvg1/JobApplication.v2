using InvoiceConnector.Application.Abstractions;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Application.Services;

/// <summary>The use cases: everything this connector can do with invoices, and the rules for doing it.</summary>
public class InvoiceService(IInvoiceReader reader, IInvoiceWriter writer, IdempotencyGuard idempotencyGuard)
{
    /// <returns>The invoice, or null if it doesn't exist.</returns>
    public Invoice? GetInvoiceById(int invoiceId) => reader.GetById(invoiceId);

    /// <summary>Returns the matching invoices, oldest first. A filter that is null is ignored.</summary>
    /// <exception cref="InvalidRequestException">The filters make no sense.</exception>
    public IReadOnlyList<Invoice> GetInvoices(DateOnly? from, DateOnly? to, string? status)
    {
        ValidateFilters(from, to, status);
        return reader.GetMany(from, to, status);
    }

    /// <summary>Creates the invoice. Repeating a request returns the existing invoice instead of creating another one.</summary>
    /// <param name="requestId">Identifies the request; the same id means the same invoice.</param>
    /// <returns>The id of the new invoice.</returns>
    /// <exception cref="InvalidRequestException">The invoice is incomplete, or the legacy system rejected it.</exception>
    /// <exception cref="TemporarilyUnavailableException">Nothing was created; try again later.</exception>
    public int CreateInvoice(string requestId, NewInvoice invoice)
    {
        ValidateNewInvoice(invoice);
        return idempotencyGuard.GetOrCreate(requestId, () => writer.Create(invoice));
    }

    /// <exception cref="InvalidRequestException">The filters make no sense.</exception>
    private static void ValidateFilters(DateOnly? from, DateOnly? to, string? status)
    {
        if (status is not null && !InvoiceStatus.All.Contains(status))
            throw new InvalidRequestException($"status must be one of: {string.Join(", ", InvoiceStatus.All)}.");
        if (from > to)
            throw new InvalidRequestException("from must not be after to.");
    }

    /// <exception cref="InvalidRequestException">The invoice is incomplete.</exception>
    private static void ValidateNewInvoice(NewInvoice invoice)
    {
        if (invoice.Lines.Count == 0)
            throw new InvalidRequestException("Invoice must have at least one line.");
        if (invoice.Lines.Any(l => string.IsNullOrWhiteSpace(l.Description)))
            throw new InvalidRequestException("Every line must have a description.");
        if (invoice.Lines.Any(l => l.VatRate is < 0 or > 100))
            throw new InvalidRequestException("vatRate must be between 0 and 100.");
    }
}
