namespace InvoiceConnector.Messaging.Dtos;

/// <summary>
/// Same shape as the "rejected" response EXERCISE.md defines for CreateInvoice. The contract
/// defines no error shape for the other message types, so we reuse this one everywhere.
/// </summary>
public record ErrorResponse(string CorrelationId, string Error)
{
    public bool Success => false;
}
