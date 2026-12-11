using System.Text.Json.Serialization;

namespace Asalapanlas.DuplicateFinder.Shared.Models;

public sealed record ScanResult(
    [property: JsonPropertyName("summary")] ScanSummary Summary,
    [property: JsonPropertyName("duplicate_names")] IReadOnlyList<DuplicateNameGroup> DuplicateNames,
    [property: JsonPropertyName("duplicate_sizes")] IReadOnlyList<DuplicateSizeGroup> DuplicateSizes,
    [property: JsonPropertyName("duplicate_exact")] IReadOnlyList<DuplicateExactGroup> DuplicateExact,
    [property: JsonPropertyName("scan_errors")] IReadOnlyList<ScanError> ScanErrors);
