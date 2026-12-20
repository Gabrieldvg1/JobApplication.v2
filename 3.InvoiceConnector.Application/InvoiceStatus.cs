namespace InvoiceConnector.Application;

/// <summary>The statuses an invoice can have in the legacy system (see db/schema.sql).</summary>
public static class InvoiceStatus
{
    public static readonly IReadOnlyList<string> All = ["DRAFT", "POSTED", "CANCELLED"];
}
