using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

/// <summary>Pure LINQ-based grouping logic. Contains no I/O.</summary>
public sealed class DuplicateDetectionService : IDuplicateDetectionService
{
    public IReadOnlyList<FileInfoModel> GetSizeCandidates(IReadOnlyList<FileInfoModel> files)
        => files
            .GroupBy(f => f.Size)
            .Where(g => g.Count() > 1)
            .SelectMany(g => g)
            .ToList();

    public IReadOnlyList<DuplicateNameGroup> FindDuplicateNames(IReadOnlyList<FileInfoModel> files)
        => files
            .GroupBy(f => f.BaseName, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new DuplicateNameGroup(g.Key, SortByLocation(g)))
            .ToList();

    public IReadOnlyList<DuplicateSizeGroup> FindDuplicateSizes(IReadOnlyList<FileInfoModel> files)
        => files
            .GroupBy(f => f.Size)
            .Where(g => g.Count() > 1)
            .OrderBy(g => g.Key)
            .Select(g => new DuplicateSizeGroup(g.Key, SortByLocation(g)))
            .ToList();

    public IReadOnlyList<DuplicateExactGroup> FindExactDuplicates(IReadOnlyList<HashedFile> hashedFiles)
        => hashedFiles
            .GroupBy(h => (h.File.Size, h.Sha256))
            .Where(g => g.Count() > 1)
            .OrderBy(g => g.Key.Size)
            .ThenBy(g => g.Key.Sha256, StringComparer.Ordinal)
            .Select(g => new DuplicateExactGroup(g.Key.Sha256, SortByLocation(g.Select(h => h.File))))
            .ToList();

    public ScanSummary BuildSummary(
        int totalFiles,
        IReadOnlyList<DuplicateNameGroup> nameGroups,
        IReadOnlyList<DuplicateSizeGroup> sizeGroups,
        IReadOnlyList<DuplicateExactGroup> exactGroups)
        => new(
            TotalFiles: totalFiles,
            TotalDuplicateByName: nameGroups.Sum(g => g.Files.Count - 1),
            TotalDuplicateBySize: sizeGroups.Sum(g => g.Files.Count - 1),
            TotalDuplicateExact: exactGroups.Sum(g => g.Files.Count - 1),
            TotalDuplicateGroupsByName: nameGroups.Count,
            TotalDuplicateGroupsBySize: sizeGroups.Count,
            TotalDuplicateGroupsExact: exactGroups.Count);

    private static List<FileInfoModel> SortByLocation(IEnumerable<FileInfoModel> files)
        => files.OrderBy(f => f.Location, StringComparer.OrdinalIgnoreCase).ToList();
}
