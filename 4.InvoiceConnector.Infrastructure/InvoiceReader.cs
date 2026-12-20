using System.Globalization;
using Chift.Exercise.Shared.Contracts;
using Dapper;
using InvoiceConnector.Application.Abstractions;
using InvoiceConnector.Application.Models;

namespace InvoiceConnector.Infrastructure;

/// <summary>Reads invoices straight from the legacy database. Never writes: that is the connector's job.</summary>
public class InvoiceReader(ILegacyAccountingConnector connector) : IInvoiceReader
{
    private static readonly string InvoiceByIdSql = SqlFile.Load("GetInvoiceById.sql");
    private static readonly string InvoiceByIdLinesSql = SqlFile.Load("GetInvoiceByIdLines.sql");
    private static readonly string InvoicesSql = SqlFile.Load("GetInvoices.sql");
    private static readonly string InvoicesLinesSql = SqlFile.Load("GetInvoicesLines.sql");

    public Invoice? GetById(int invoiceId)
    {
        using var connection = connector.OpenConnection();

        var invoice = connection.QuerySingleOrDefault<InvoiceRow>(InvoiceByIdSql, new { invoiceId });
        if (invoice is null)
            return null;

        var lines = connection.Query<LineRow>(InvoiceByIdLinesSql, new { invoiceId });
        return ToInvoice(invoice, lines);
    }

    public IReadOnlyList<Invoice> GetMany(DateOnly? from, DateOnly? to, string? status)
    {
        var before = to == DateOnly.MaxValue ? null : to?.AddDays(1);
        var filter = new { from = ToSqlDate(from), before = ToSqlDate(before), status };

        using var connection = connector.OpenConnection();

        var invoices = connection.Query<InvoiceRow>(InvoicesSql, filter);
        var linesByInvoice = connection.Query<LineRow>(InvoicesLinesSql, filter).ToLookup(l => l.InvoiceId);

        return invoices.Select(i => ToInvoice(i, linesByInvoice[i.Id])).ToList();
    }

    private static string? ToSqlDate(DateOnly? date) => date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Invoice ToInvoice(InvoiceRow row, IEnumerable<LineRow> lines) => new(
        row.Id,
        row.Number,
        row.CustomerId is { } customerId ? new Customer(customerId, row.CustomerCode!, row.CustomerName!) : null,
        DateOnly.FromDateTime(row.Date),
        row.Status,
        RoundMoney(row.TotalExclTax),
        RoundMoney(row.TotalInclTax),
        lines.Select(l => new InvoiceLine(l.Description, l.Quantity, l.UnitPrice, l.VatRate)).ToList());

    private static decimal RoundMoney(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    private class InvoiceRow
    {
        public int Id { get; set; }
        public string Number { get; set; } = "";
        public DateTime Date { get; set; }
        public string Status { get; set; } = "";
        public decimal TotalExclTax { get; set; }
        public decimal TotalInclTax { get; set; }
        public int? CustomerId { get; set; }
        public string? CustomerCode { get; set; }
        public string? CustomerName { get; set; }
    }

    private class LineRow
    {
        public int InvoiceId { get; set; }
        public string Description { get; set; } = "";
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal VatRate { get; set; }
    }
}
