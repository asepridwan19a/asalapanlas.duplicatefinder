using System.Text.Encodings.Web;
using System.Text.Json;
using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

public sealed class JsonReportService : IJsonReportService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        // Keeps non-ASCII file names readable; safe because the output is a file, not HTML.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string? ValidateOutputFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);

            // Probe write access; DeleteOnClose removes the probe file when the stream is disposed.
            var probePath = Path.Combine(folder, $".write-test-{Guid.NewGuid():N}.tmp");
            using var probe = new FileStream(probePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return $"Output folder cannot be used: {ex.Message}";
        }
    }

    public async Task<string> SaveAsync(ScanResult result, string outputFolder, CancellationToken cancellationToken)
    {
        var baseName = $"duplicate-scan_{DateTime.Now:yyyyMMdd_HHmmss_fff}";
        var path = Path.Combine(outputFolder, baseName + ".json");

        // Never overwrite an earlier report, even if two scans finish within the same millisecond.
        for (var n = 1; File.Exists(path); n++)
        {
            path = Path.Combine(outputFolder, $"{baseName}_{n}.json");
        }

        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
        await JsonSerializer.SerializeAsync(stream, result, SerializerOptions, cancellationToken);

        return Path.GetFullPath(path);
    }
}
