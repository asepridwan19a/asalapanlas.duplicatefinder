using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IDuplicateFinderService
{
    Task<ScanResult> RunAsync(string targetFolder, IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}
