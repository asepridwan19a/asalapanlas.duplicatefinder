namespace Asalapanlas.DuplicateFinder.Shared.Models;

/// <summary>Snapshot of a long-running operation reported to the UI. Counts are optional per stage.</summary>
public sealed record ScanProgress(string Status, int? FilesChecked = null, int? FoldersChecked = null);
