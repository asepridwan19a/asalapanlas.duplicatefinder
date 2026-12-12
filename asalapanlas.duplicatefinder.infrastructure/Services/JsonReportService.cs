using System.Text.Encodings.Web;
using System.Text.Json;
using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

public sealed class JsonReportService : IJsonReportService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        // Compact output keeps report files small; indentation adds whitespace to every node.
        WriteIndented = false,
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

    public string BuildFileName(DateTime timestamp)
        => $"duplicate-scan_{timestamp:yyyyMMdd_HHmmss_fff}.json";

    public async Task<string> SaveAsync(ScanResult result, string outputFolder, CancellationToken cancellationToken)
    {
        var baseName = Path.GetFileNameWithoutExtension(BuildFileName(DateTime.Now));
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

    public async Task SaveToFileAsync(ScanResult result, string filePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
        await JsonSerializer.SerializeAsync(stream, result, SerializerOptions, cancellationToken);
    }

    public async Task<ScanResult> LoadAsync(string filePath, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous);

        ScanResult? result;
        try
        {
            result = await JsonSerializer.DeserializeAsync<ScanResult>(stream, cancellationToken: cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"The file is not a valid duplicate scan report: {ex.Message}", ex);
        }

        if (result is null
            || result.Summary is null
            || result.DuplicateNames is null
            || result.DuplicateSizes is null
            || result.DuplicateExact is null
            || result.ScanErrors is null
            || result.DuplicateNames.Any(g => g.Files is null)
            || result.DuplicateSizes.Any(g => g.Files is null)
            || result.DuplicateExact.Any(g => g.Files is null))
        {
            throw new InvalidDataException("The file is empty or is not a valid duplicate scan report.");
        }

        return result;
    }
}
