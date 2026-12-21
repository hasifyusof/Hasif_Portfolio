using System.Globalization;

namespace Portfolio.Infrastructure.DataToInsight.Profiling;

internal static class DatasetValueParser
{
    public static bool TryNumber(string? value, out double result) => double.TryParse(
        value,
        NumberStyles.Float | NumberStyles.AllowThousands,
        CultureInfo.InvariantCulture,
        out result)
        && double.IsFinite(result);

    public static bool TryDate(string? value, out DateTimeOffset result) => DateTimeOffset.TryParse(
        value,
        CultureInfo.InvariantCulture,
        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
        out result);
}
