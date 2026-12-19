namespace Portfolio.Domain.PdfToolkit;

public sealed record PdfPage
{
    public PdfPage(int number, int rotationDegrees = 0)
    {
        if (number < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(number), "Page numbers are one-based and must be positive.");
        }

        if (rotationDegrees is not (0 or 90 or 180 or 270))
        {
            throw new ArgumentOutOfRangeException(nameof(rotationDegrees), "Rotation must be 0, 90, 180, or 270 degrees.");
        }

        Number = number;
        RotationDegrees = rotationDegrees;
    }

    public int Number { get; }

    public int RotationDegrees { get; }
}
