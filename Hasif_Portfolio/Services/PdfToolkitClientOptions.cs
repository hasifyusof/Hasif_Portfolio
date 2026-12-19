namespace Hasif_Portfolio.Services;

public sealed class PdfToolkitClientOptions
{
    public const string SectionName = "PdfToolkitApi";

    public string BaseAddress { get; set; } = "http://localhost:5050/";

    public int MaximumFileSizeBytes { get; set; } = 25 * 1024 * 1024;

    public int MaximumFilesPerOperation { get; set; } = 10;
}
