using InvoiceConnector.KeyTests.Support;

namespace InvoiceConnector.KeyTests;

// What happens to each message: is it answered, and is it removed from the queue or delivered again?
public sealed class MessageHandlingTests : IDisposable
{
    private const bool Removed = true;
    private const bool DeliveredAgain = false;

    private const string Create = """{ "type": "CreateInvoice", "correlationId": "m", "invoiceDate": "2026-06-01", "lines": [{ "description": "A", "quantity": 1, "unitPrice": 10, "vatRate": 21 }] }""";

    private readonly TestApp _app = new();

    public void Dispose() => _app.Dispose();

    // 3. Validation: a wrong request gets a clear error and nothing is written.
    [Theory]
    [InlineData("""{ "type": "SomethingUnknown", "correlationId": "m" }""", "Unknown message type: SomethingUnknown")]
    [InlineData("""{ "type": "GetInvoiceById", "correlationId": "m" }""", "invoiceId is required.")]
    [InlineData("""{ "type": "GetInvoices", "correlationId": "m", "status": "POSTD" }""", "status must be one of: DRAFT, POSTED, CANCELLED.")]
    [InlineData("""{ "type": "CreateInvoice", "correlationId": "m", "invoiceDate": "2026-06-01" }""", "Invoice must have at least one line.")]
    public void Answers_wrong_requests_with_an_error(string message, string expectedError)
    {
        Assert.Equal(Removed, _app.Dispatcher.Dispatch(message));

        var response = _app.ResponseFor("m");
        Assert.False(response.GetProperty("success").GetBoolean());
        Assert.Equal(expectedError, response.GetProperty("error").GetString());
        Assert.Equal(0, _app.Database.CountInvoices());
    }

    // 4. Retries and redelivery: a temporary SDK failure goes back to the queue and the invoice is still created once.
    [Fact]
    public void Create_that_is_temporarily_impossible_is_delivered_again_and_created_once()
    {
        _app.Connector.FailNextCreates(4, TestConnector.TemporaryError); // more than the writer retries
        Assert.Equal(DeliveredAgain, _app.Dispatcher.Dispatch(Create));
        Assert.Empty(_app.Responses);

        Assert.Equal(Removed, _app.Dispatcher.Dispatch(Create));
        Assert.Equal(1, _app.Database.CountInvoices());
    }

    // 5. At-most-once: after an unknown error the invoice may exist, so it is never tried again.
    [Fact]
    public void Create_with_an_unknown_error_is_answered_and_never_repeated()
    {
        _app.Connector.FailNextCreates(1, TestConnector.UnknownError);

        Assert.Equal(Removed, _app.Dispatcher.Dispatch(Create));
        Assert.Equal(Removed, _app.Dispatcher.Dispatch(Create)); // the queue delivers it twice

        Assert.Equal(1, _app.Connector.Calls);
        Assert.Equal(2, _app.Responses.Count);
        Assert.All(_app.Responses, r =>
        {
            Assert.Contains("may or may not have been carried out", r);
            Assert.DoesNotContain("something odd", r); // no internal details
        });
    }

    // 6. Idempotency under concurrency: the same message delivered 20 times at once creates one invoice.
    [Fact]
    public void Same_create_delivered_many_times_at_once_creates_one_invoice()
    {
        Parallel.For(0, 20, _ => _app.Dispatcher.Dispatch(Create));

        Assert.Equal(20, _app.Responses.Count);
        Assert.Single(_app.Responses.Distinct());
        Assert.Equal(1, _app.Database.CountInvoices());
    }
}
