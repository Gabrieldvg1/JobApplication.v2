using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Application.Abstractions;

public interface IInvoiceWriter
{
    /// <summary>Creates the invoice and waits until the legacy system is done. Can be called from any thread.</summary>
    /// <returns>The id assigned by the legacy system.</returns>
    /// <exception cref="InvalidRequestException">The legacy system rejected the invoice.</exception>
    /// <exception cref="TemporarilyUnavailableException">Nothing was created; try again later.</exception>
    int Create(NewInvoice invoice);
}
