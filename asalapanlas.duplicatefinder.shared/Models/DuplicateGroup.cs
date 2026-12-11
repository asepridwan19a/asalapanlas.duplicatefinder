using System.Text.Json.Serialization;

namespace Asalapanlas.DuplicateFinder.Shared.Models;

public sealed record DuplicateNameGroup(
    [property: JsonPropertyName("file_name")] string FileName,
    [property: JsonPropertyName("files")] IReadOnlyList<FileInfoModel> Files);

public sealed record DuplicateSizeGroup(
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("files")] IReadOnlyList<FileInfoModel> Files);

public sealed record DuplicateExactGroup(
    [property: JsonPropertyName("hash")] string Hash,
    [property: JsonPropertyName("files")] IReadOnlyList<FileInfoModel> Files);
