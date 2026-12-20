namespace InvoiceConnector.Application.Exceptions;

/// <summary>
/// The legacy system can't do this right now, and nothing was saved. It is safe to try the same request
/// again later. Never throw this when the invoice might have been created.
/// </summary>
public class TemporarilyUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);
