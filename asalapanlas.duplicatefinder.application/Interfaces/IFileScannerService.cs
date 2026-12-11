using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.Application.Interfaces;

public interface IFileScannerService
{
    Task<FileScanOutput> ScanAsync(string rootFolder, IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}
