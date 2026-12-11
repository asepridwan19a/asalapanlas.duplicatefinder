namespace Asalapanlas.DuplicateFinder.Shared.Models;

/// <summary>Files whose metadata was read successfully, plus errors for entries that could not be accessed.</summary>
public sealed record FileScanOutput(IReadOnlyList<FileInfoModel> Files, IReadOnlyList<ScanError> Errors);

public sealed record HashedFile(FileInfoModel File, string Sha256);

public sealed record HashOutput(IReadOnlyList<HashedFile> HashedFiles, IReadOnlyList<ScanError> Errors);
