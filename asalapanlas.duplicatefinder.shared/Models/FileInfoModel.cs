using System.Text.Json.Serialization;

namespace Asalapanlas.DuplicateFinder.Shared.Models;

public sealed record FileInfoModel
{
    [JsonPropertyName("full_name")]
    public required string FullName { get; init; }

    [JsonPropertyName("location")]
    public required string Location { get; init; }

    [JsonPropertyName("size")]
    public required long Size { get; init; }

    [JsonPropertyName("file_type")]
    public required string FileType { get; init; }

    // Dotfiles such as ".gitignore" have an empty base name, so fall back to the full name.
    [JsonIgnore]
    public string BaseName
    {
        get
        {
            var name = Path.GetFileNameWithoutExtension(FullName);
            return string.IsNullOrEmpty(name) ? FullName : name;
        }
    }
}
