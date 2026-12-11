using System.Text.Json.Serialization;

namespace Asalapanlas.DuplicateFinder.Shared.Models;

public sealed record ScanSummary(
    [property: JsonPropertyName("total_files")] int TotalFiles,
    [property: JsonPropertyName("total_duplicate_by_name")] int TotalDuplicateByName,
    [property: JsonPropertyName("total_duplicate_by_size")] int TotalDuplicateBySize,
    [property: JsonPropertyName("total_duplicate_exact")] int TotalDuplicateExact,
    [property: JsonPropertyName("total_duplicate_groups_by_name")] int TotalDuplicateGroupsByName,
    [property: JsonPropertyName("total_duplicate_groups_by_size")] int TotalDuplicateGroupsBySize,
    [property: JsonPropertyName("total_duplicate_groups_exact")] int TotalDuplicateGroupsExact);
