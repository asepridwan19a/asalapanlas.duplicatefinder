using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IFileHashService
{
    Task<HashOutput> ComputeHashesAsync(IReadOnlyList<FileInfoModel> files, IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}
