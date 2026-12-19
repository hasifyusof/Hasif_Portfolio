namespace Portfolio.Application.PdfToolkit;

public sealed class PdfToolkitOptions
{
    public const string SectionName = "PdfToolkit";

    public int MaximumFileSizeBytes { get; set; } = 25 * 1024 * 1024;

    public long MaximumInMemoryBytes { get; set; } = 250 * 1024 * 1024;

    public int MaximumFilesPerOperation { get; set; } = 10;

    public TimeSpan InMemoryRetention { get; set; } = TimeSpan.FromMinutes(30);

    public int BackgroundProcessingThresholdBytes { get; set; } = 10 * 1024 * 1024;

    public int MaximumPageCount { get; set; } = 500;

    public int MaximumQueuedOperations { get; set; } = 100;

    public void Validate()
    {
        if (MaximumFileSizeBytes <= 0)
        {
            throw new InvalidOperationException("PDF maximum file size must be positive.");
        }

        if (MaximumInMemoryBytes < MaximumFileSizeBytes)
        {
            throw new InvalidOperationException("PDF maximum in-memory bytes must be at least the maximum file size.");
        }

        if (MaximumFilesPerOperation <= 0)
        {
            throw new InvalidOperationException("PDF maximum files per operation must be positive.");
        }

        if (InMemoryRetention < TimeSpan.FromSeconds(1))
        {
            throw new InvalidOperationException("PDF in-memory retention must be at least one second.");
        }

        if (BackgroundProcessingThresholdBytes <= 0)
        {
            throw new InvalidOperationException("PDF background processing threshold must be positive.");
        }

        if (MaximumPageCount <= 0)
        {
            throw new InvalidOperationException("PDF maximum page count must be positive.");
        }

        if (MaximumQueuedOperations <= 0)
        {
            throw new InvalidOperationException("PDF maximum queued operations must be positive.");
        }
    }
}
