using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IDuplicateDetectionService
{
    /// <summary>Files whose size is shared with at least one other file; only these need hashing.</summary>
    IReadOnlyList<FileInfoModel> GetSizeCandidates(IReadOnlyList<FileInfoModel> files);

    IReadOnlyList<DuplicateNameGroup> FindDuplicateNames(IReadOnlyList<FileInfoModel> files);

    IReadOnlyList<DuplicateSizeGroup> FindDuplicateSizes(IReadOnlyList<FileInfoModel> files);

    IReadOnlyList<DuplicateExactGroup> FindExactDuplicates(IReadOnlyList<HashedFile> hashedFiles);

    ScanSummary BuildSummary(
        int totalFiles,
        IReadOnlyList<DuplicateNameGroup> nameGroups,
        IReadOnlyList<DuplicateSizeGroup> sizeGroups,
        IReadOnlyList<DuplicateExactGroup> exactGroups);
}
