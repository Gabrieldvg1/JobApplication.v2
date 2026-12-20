namespace InvoiceConnector.Application.Exceptions;

/// <summary>The request itself is wrong. The message is sent back to the caller, so keep it safe to share.</summary>
public class InvalidRequestException(string message, Exception? innerException = null) : Exception(message, innerException);
