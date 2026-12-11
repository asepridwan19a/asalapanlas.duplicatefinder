using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

namespace Asalapanlas.DuplicateFinder.Infrastructure.Services;

/// <summary>
/// Iteratively walks the folder tree (no recursion, so deep trees cannot overflow the stack).
/// Reparse points (symbolic links, junctions) are skipped so a link can never lead back to an ancestor.
/// Inaccessible folders and files are recorded as scan errors and do not stop the scan.
/// </summary>
public sealed class FileScannerService : IFileScannerService
{
    private const int ProgressFileStep = 500;
    private const int ProgressFolderStep = 50;

    private static readonly EnumerationOptions EntryOptions = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = false,
        AttributesToSkip = 0,
        ReturnSpecialDirectories = false
    };

    public Task<FileScanOutput> ScanAsync(string rootFolder, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
        => Task.Run(() => Scan(rootFolder, progress, cancellationToken), cancellationToken);

    private static FileScanOutput Scan(string rootFolder, IProgress<ScanProgress>? progress, CancellationToken ct)
    {
        var files = new List<FileInfoModel>();
        var errors = new List<ScanError>();
        var pendingFolders = new Stack<DirectoryInfo>();
        pendingFolders.Push(new DirectoryInfo(rootFolder));

        int foldersChecked = 0;
        int lastReportedFiles = 0;
        int lastReportedFolders = 0;

        while (pendingFolders.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var folder = pendingFolders.Pop();

            try
            {
                foreach (var entry in folder.EnumerateFileSystemInfos("*", EntryOptions))
                {
                    ct.ThrowIfCancellationRequested();

                    if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint))
                    {
                        continue;
                    }

                    if (entry is DirectoryInfo subFolder)
                    {
                        pendingFolders.Push(subFolder);
                    }
                    else if (entry is FileInfo file)
                    {
                        TryAddFile(file, files, errors);
                    }
                }

                foldersChecked++;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                errors.Add(ScanError.FromException(folder.FullName, "scan-folder", ex));
            }

            if (files.Count - lastReportedFiles >= ProgressFileStep || foldersChecked - lastReportedFolders >= ProgressFolderStep)
            {
                progress?.Report(new ScanProgress("Scanning files...", files.Count, foldersChecked));
                lastReportedFiles = files.Count;
                lastReportedFolders = foldersChecked;
            }
        }

        progress?.Report(new ScanProgress("Scanning files...", files.Count, foldersChecked));
        return new FileScanOutput(files, errors);
    }

    private static void TryAddFile(FileInfo file, List<FileInfoModel> files, List<ScanError> errors)
    {
        try
        {
            var extension = file.Extension.TrimStart('.');

            files.Add(new FileInfoModel
            {
                FullName = file.Name,
                Location = file.FullName,
                Size = file.Length,
                FileType = extension.Length == 0 ? "unknown" : extension.ToLowerInvariant()
            });
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            errors.Add(ScanError.FromException(file.FullName, "read-metadata", ex));
        }
    }
}
