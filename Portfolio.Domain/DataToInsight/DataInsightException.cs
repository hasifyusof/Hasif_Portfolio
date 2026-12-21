namespace Portfolio.Domain.DataToInsight;

public sealed class DataInsightException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
