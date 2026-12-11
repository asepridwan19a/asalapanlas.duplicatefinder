using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IJsonReportService
{
    /// <summary>Creates the folder if needed and verifies it is writable. Returns an error message, or null when valid.</summary>
    string? ValidateOutputFolder(string folder);

    /// <summary>Writes the report to a timestamped JSON file and returns its full path.</summary>
    Task<string> SaveAsync(ScanResult result, string outputFolder, CancellationToken cancellationToken);
}
