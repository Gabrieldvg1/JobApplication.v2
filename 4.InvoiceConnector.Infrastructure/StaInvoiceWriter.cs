using System.Collections.Concurrent;
using Chift.Exercise.Shared.Contracts;
using Chift.Exercise.Shared.Models;
using InvoiceConnector.Application.Abstractions;
using InvoiceConnector.Application.Exceptions;
using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Infrastructure;

/// <summary>
/// Creates invoices through the legacy SDK, which must be called from an STA thread and never by
/// two threads at once. One dedicated STA thread makes all the calls, one after another; callers
/// put their invoice in a queue and wait for the result.
/// </summary>
public sealed class StaInvoiceWriter : IInvoiceWriter
{
    private readonly ILegacyAccountingConnector _connector;
    private readonly BlockingCollection<PendingInvoice> _pendingInvoices = new();

    private record PendingInvoice(LegacyInvoiceWriteModel Invoice, TaskCompletionSource<int> Result);

    public StaInvoiceWriter(ILegacyAccountingConnector connector)
    {
        _connector = connector;
        var thread = new Thread(ProcessPendingInvoices)
        {
            Name = "Legacy SDK (STA)",
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public int Create(NewInvoice invoice)
    {
        var pending = new PendingInvoice(ToLegacyModel(invoice), new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously));
        _pendingInvoices.Add(pending);

        try
        {
            return pending.Result.Task.GetAwaiter().GetResult();
        }
        catch (ArgumentException ex)
        {
            throw new InvalidRequestException(ex.Message.Replace($" (Parameter '{ex.ParamName}')", ""), ex);
        }
    }

    private void ProcessPendingInvoices()
    {
        foreach (var pending in _pendingInvoices.GetConsumingEnumerable())
        {
            try
            {
                pending.Result.SetResult(_connector.CreateInvoice(pending.Invoice));
            }
            catch (Exception ex)
            {
                pending.Result.SetException(ex);
            }
        }
    }

    private static LegacyInvoiceWriteModel ToLegacyModel(NewInvoice invoice) => new()
    {
        CustomerId = invoice.CustomerId,
        InvoiceDate = invoice.Date.ToDateTime(TimeOnly.MinValue),
        Lines = invoice.Lines.Select(l => new LegacyInvoiceLineWriteModel
        {
            Description = l.Description,
            Quantity = l.Quantity,
            UnitPrice = l.UnitPrice,
            VatRate = l.VatRate
        }).ToList()
    };
}
