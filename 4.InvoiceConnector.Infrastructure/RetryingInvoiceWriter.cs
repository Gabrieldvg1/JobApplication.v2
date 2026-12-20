using System.Runtime.InteropServices;
using InvoiceConnector.Application.Abstractions;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Models;
using Microsoft.Extensions.Logging;

namespace InvoiceConnector.Infrastructure;

/// <summary>
/// Tries again when the legacy engine reports a temporary failure, with a growing pause in between.
/// The pause happens on the caller's thread, so the STA thread stays free for other invoices.
/// </summary>
public class RetryingInvoiceWriter(
    IInvoiceWriter writer, ILogger<RetryingInvoiceWriter> logger, TimeSpan? firstDelay = null) : IInvoiceWriter
{
    private const int MaxAttempts = 4;

    private const int TransientFailure = unchecked((int)0x80040201);

    private readonly TimeSpan _firstDelay = firstDelay ?? TimeSpan.FromMilliseconds(200);

    public int Create(NewInvoice invoice)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return writer.Create(invoice);
            }
            catch (COMException ex) when (ex.HResult == TransientFailure)
            {
                if (attempt == MaxAttempts)
                    throw new TemporarilyUnavailableException($"The legacy engine still failed after {MaxAttempts} attempts.", ex);

                var delay = _firstDelay * Math.Pow(2, attempt - 1);
                logger.LogWarning("Temporary failure in the legacy engine, attempt {Attempt} of {MaxAttempts}. Next attempt in {Delay} ms: {Reason}",
                    attempt, MaxAttempts, delay.TotalMilliseconds, ex.Message);
                Thread.Sleep(delay);
            }
        }
    }
}
