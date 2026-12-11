using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Asalapanlas.DuplicateFinder.Wpf.Services.Previews;

public sealed class ImagePreviewProvider : IFilePreviewProvider
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp"
    };

    public bool CanPreview(string extension) => Extensions.Contains(extension);

    public async Task<FrameworkElement> CreateAsync(string fullPath, CancellationToken cancellationToken)
    {
        // Read the bytes asynchronously and decode from memory, so the file is not locked
        // and the decoded bitmap is fully loaded before it is shown.
        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();

        using var memory = new MemoryStream(bytes);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = memory;
        bitmap.EndInit();
        bitmap.Freeze();

        return new System.Windows.Controls.Image
        {
            Source = bitmap,
            Stretch = System.Windows.Media.Stretch.Uniform
        };
    }
}
