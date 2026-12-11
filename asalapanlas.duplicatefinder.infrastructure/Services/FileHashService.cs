using System.Collections.Concurrent;
using System.Security.Cryptography;
using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

/// <summary>
/// Computes SHA-256 hashes by streaming each file through a buffered FileStream,
/// so file contents are never loaded fully into memory. Hashing runs with bounded parallelism.
/// </summary>
public sealed class FileHashService : IFileHashService
{
    private const int BufferSize = 81920;
    private const int ProgressStep = 100;

    private static readonly int MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount, 1, 4);

    public async Task<HashOutput> ComputeHashesAsync(
        IReadOnlyList<FileInfoModel> files,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var hashedFiles = new ConcurrentBag<HashedFile>();
        var errors = new ConcurrentBag<ScanError>();
        int processed = 0;
        int total = files.Count;

        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = MaxDegreeOfParallelism,
            CancellationToken = cancellationToken
        };

        progress?.Report(new ScanProgress($"Detecting exact duplicates... 0/{total:N0}"));

        await Parallel.ForEachAsync(files, options, async (file, token) =>
        {
            try
            {
                var hash = await ComputeSha256Async(file.Location, token);
                hashedFiles.Add(new HashedFile(file, hash));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                errors.Add(ScanError.FromException(file.Location, "hash", ex));
            }

            int done = Interlocked.Increment(ref processed);
            if (done % ProgressStep == 0 || done == total)
            {
                progress?.Report(new ScanProgress($"Detecting exact duplicates... {done:N0}/{total:N0}"));
            }
        });

        return new HashOutput(hashedFiles.ToList(), errors.ToList());
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(
            path,
            new FileStreamOptions
            {
                Mode = FileMode.Open,
                Access = FileAccess.Read,
                Share = FileShare.ReadWrite,
                Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
                BufferSize = BufferSize
            });

        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
