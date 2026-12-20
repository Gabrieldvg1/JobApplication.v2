using InvoiceConnector.KeyTests.Support;
using InvoiceConnector.WindowsService;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace InvoiceConnector.KeyTests;

// Whole conversations, compared with the JSON contract in EXERCISE.md.
public sealed class EndToEndTests : IDisposable
{
    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    // 1. Happy path: every message type answers with the exact JSON of the contract.
    [Fact]
    public void Responses_have_the_exact_shape_of_the_contract()
    {
        _app.Database.Execute("""
            INSERT INTO CUSTOMERS VALUES (7, 'C-007', 'Acme Corp');
            INSERT INTO INVOICES VALUES (42, 'INV-1A2B3C4D', 7, '2026-03-15 00:00:00', 'POSTED', 300, 363);
            INSERT INTO INVOICE_LINES (INVOICE_ID, DESCRIPTION, QUANTITY, UNIT_PRICE, VAT_RATE) VALUES (42, 'Consulting', 2, 150, 21);
            """);
        const string invoice = """{"id":42,"number":"INV-1A2B3C4D","customer":{"id":7,"code":"C-007","name":"Acme Corp"},"date":"2026-03-15","status":"POSTED","totalExclTax":300,"totalInclTax":363,"lines":[{"description":"Consulting","quantity":2,"unitPrice":150,"vatRate":21}]}""";

        AssertResponse(
            """{ "type": "GetInvoices", "correlationId": "r1", "from": "2026-01-01", "to": "2026-06-30", "status": "POSTED" }""",
            """{"correlationId":"r1","invoices":[""" + invoice + "]}");
        AssertResponse(
            """{ "type": "GetInvoiceById", "correlationId": "r2", "invoiceId": 42 }""",
            """{"correlationId":"r2","found":true,"invoice":""" + invoice + "}");
        AssertResponse(
            """{ "type": "GetInvoiceById", "correlationId": "r3", "invoiceId": 43 }""",
            """{"correlationId":"r3","found":false,"invoice":null}""");
        AssertResponse(
            """{ "type": "CreateInvoice", "correlationId": "w1", "customerId": 7, "invoiceDate": "2026-06-01", "lines": [{ "description": "Consulting", "quantity": 2, "unitPrice": 150.00, "vatRate": 21 }] }""",
            """{"correlationId":"w1","success":true,"invoiceId":43}""");
    }

    // 2. The real service, built as Program.cs builds it, processes the provided sample messages.
    [Fact]
    public async Task Service_processes_the_sample_messages_and_stops()
    {
        using var database = new TestDatabase();
        using (var host = BuildHost(database.FilePath))
        {
            await host.StartAsync();
            Wait.Until(() => database.CountInvoices() == 2);
            await host.StopAsync();
        }
        Assert.Equal(2, database.CountInvoices());
    }

    private void AssertResponse(string message, string expectedJson) => Assert.Equal(expectedJson, _app.Send(message).GetRawText());

    private static IHost BuildHost(string databasePath)
    {
        var builder = Host.CreateApplicationBuilder([$"--Connector:DatabasePath={databasePath}"]);
        builder.Logging.ClearProviders(); // .NET would also write to the Windows Event Log
        builder.Services.AddInvoiceConnector();
        return builder.Build();
    }
}
