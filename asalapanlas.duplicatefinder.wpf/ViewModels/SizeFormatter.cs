namespace Asalapanlas.DuplicateFinder.Wpf.ViewModels;

/// <summary>Formats totals for the result tree headers. Values below 0.5 MB are shown in KB so small groups are readable.</summary>
internal static class SizeFormatter
{
    private const double BytesPerKilobyte = 1024.0;
    private const double BytesPerMegabyte = 1024.0 * 1024.0;
    private const double KilobyteThresholdBytes = 0.5 * BytesPerMegabyte;

    public static string FormatTotal(long bytes)
        => bytes < KilobyteThresholdBytes
            ? $"{bytes / BytesPerKilobyte:N2} KB"
            : $"{bytes / BytesPerMegabyte:N2} MB";
}