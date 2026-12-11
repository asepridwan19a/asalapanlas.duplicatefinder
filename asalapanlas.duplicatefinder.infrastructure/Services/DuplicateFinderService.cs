using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

/// <summary>
/// Orchestrates the pipeline: scan, size candidates, exact hashing, name/size/exact grouping, and summary.
/// Holds no state between runs, so each search starts clean.
/// </summary>
public sealed class DuplicateFinderService : IDuplicateFinderService
{
    private readonly IFileScannerService _scanner;
    private readonly IFileHashService _hashService;
    private readonly IDuplicateDetectionService _detectionService;

    public DuplicateFinderService(
        IFileScannerService scanner,
        IFileHashService hashService,
        IDuplicateDetectionService detectionService)
    {
        _scanner = scanner;
        _hashService = hashService;
        _detectionService = detectionService;
    }

    public async Task<ScanResult> RunAsync(string targetFolder, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        var scan = await _scanner.ScanAsync(targetFolder, progress, cancellationToken);
        var errors = new List<ScanError>(scan.Errors);

        progress?.Report(new ScanProgress("Analyzing duplicate file sizes..."));
        var sizeCandidates = _detectionService.GetSizeCandidates(scan.Files);

        var hashOutput = await _hashService.ComputeHashesAsync(sizeCandidates, progress, cancellationToken);
        errors.AddRange(hashOutput.Errors);

        // A file that could not be hashed is not counted as examined and is excluded from every category.
        var failedPaths = new HashSet<string>(hashOutput.Errors.Select(e => e.Path), StringComparer.OrdinalIgnoreCase);
        var examinedFiles = failedPaths.Count == 0
            ? scan.Files
            : scan.Files.Where(f => !failedPaths.Contains(f.Location)).ToList();

        progress?.Report(new ScanProgress("Analyzing duplicate filenames..."));
        var nameGroups = _detectionService.FindDuplicateNames(examinedFiles);
        var sizeGroups = _detectionService.FindDuplicateSizes(examinedFiles);
        var exactGroups = _detectionService.FindExactDuplicates(hashOutput.HashedFiles);

        var summary = _detectionService.BuildSummary(examinedFiles.Count, nameGroups, sizeGroups, exactGroups);

        return new ScanResult(summary, nameGroups, sizeGroups, exactGroups, errors);
    }
}
