namespace Portfolio.Domain.PdfToolkit;

public sealed class PdfOperationException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = string.IsNullOrWhiteSpace(code)
        ? throw new ArgumentException("An operation error code is required.", nameof(code))
        : code;
}
