using System.Text.Json.Serialization;

namespace Asalapanlas.DuplicateFinder.Shared.Models;

public sealed record ScanError(
    [property: JsonPropertyName("path")] string Path,
    [property: JsonPropertyName("stage")] string Stage,
    [property: JsonPropertyName("message")] string Message)
{
    public static ScanError FromException(string path, string stage, Exception exception)
        => new(path, stage, exception.Message);
}
