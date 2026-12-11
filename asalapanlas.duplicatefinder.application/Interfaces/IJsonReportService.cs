using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IJsonReportService
{
    /// <summary>Creates the folder if needed and verifies it is writable. Returns an error message, or null when valid.</summary>
    string? ValidateOutputFolder(string folder);

    /// <summary>Default report file name for a timestamp, e.g. duplicate-scan_yyyyMMdd_HHmmss_fff.json.</summary>
    string BuildFileName(DateTime timestamp);

    /// <summary>Writes the report to a timestamped JSON file and returns its full path.</summary>
    Task<string> SaveAsync(ScanResult result, string outputFolder, CancellationToken cancellationToken);

    /// <summary>Writes the report to an exact file path, replacing an existing file.</summary>
    Task SaveToFileAsync(ScanResult result, string filePath, CancellationToken cancellationToken);

    /// <summary>Reads a report written by this service. Throws InvalidDataException when the content is not a valid report.</summary>
    Task<ScanResult> LoadAsync(string filePath, CancellationToken cancellationToken);
}
