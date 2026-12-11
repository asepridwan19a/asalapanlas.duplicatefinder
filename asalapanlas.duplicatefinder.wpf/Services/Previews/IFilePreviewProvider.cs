using System.Windows;

namespace Asalapanlas.DuplicateFinder.Wpf.Services.Previews;

/// <summary>
/// Extension point for file previews. Add a provider and register it in the composition root to support a new file type.
/// </summary>
public interface IFilePreviewProvider
{
    bool CanPreview(string extension);

    /// <summary>Builds the preview content. Runs on the UI thread and must not block on large I/O.</summary>
    Task<FrameworkElement> CreateAsync(string fullPath, CancellationToken cancellationToken);
}
