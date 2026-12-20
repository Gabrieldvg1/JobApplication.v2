using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Application.Abstractions;

public interface IInvoiceReader
{
    /// <returns>The invoice, or null if it doesn't exist.</returns>
    Invoice? GetById(int invoiceId);

    /// <summary>Returns the matching invoices, oldest first.</summary>
    /// <param name="from">First day to include, or null for no lower limit.</param>
    /// <param name="to">Last day to include (the whole day), or null for no upper limit.</param>
    /// <param name="status">Exact status, or null for all.</param>
    IReadOnlyList<Invoice> GetMany(DateOnly? from, DateOnly? to, string? status);
}
