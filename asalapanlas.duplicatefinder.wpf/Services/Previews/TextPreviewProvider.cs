using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Asalapanlas.DuplicateFinder.Wpf.Services.Previews;

public sealed class TextPreviewProvider : IFilePreviewProvider
{
    // Limit how much of a file is read, so very large files do not fill memory or freeze the UI.
    public const int MaxBytes = 256 * 1024;

    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".csv", ".json", ".xml", ".md", ".cs", ".ini", ".cfg", ".yaml", ".yml"
    };

    public bool CanPreview(string extension) => Extensions.Contains(extension);

    public async Task<FrameworkElement> CreateAsync(string fullPath, CancellationToken cancellationToken)
    {
        var length = new FileInfo(fullPath).Length;
        var buffer = new byte[Math.Min(length, MaxBytes)];

        await using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 4096, FileOptions.Asynchronous))
        {
            var read = 0;
            while (read < buffer.Length)
            {
                var n = await stream.ReadAsync(buffer.AsMemory(read), cancellationToken);
                if (n == 0)
                {
                    break;
                }

                read += n;
            }
        }

        var text = System.Text.Encoding.UTF8.GetString(buffer);
        if (length > MaxBytes)
        {
            text += $"{Environment.NewLine}{Environment.NewLine}... preview limited to the first {MaxBytes / 1024} KB.";
        }

        return new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock
            {
                Text = text,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                TextWrapping = TextWrapping.NoWrap,
                Margin = new Thickness(8)
            }
        };
    }
}
