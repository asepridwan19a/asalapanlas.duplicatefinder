using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Asalapanlas.DuplicateFinder.Wpf.Services.Previews;

/// <summary>Opens the preview window for a file, choosing a provider by extension.</summary>
public sealed class PreviewWindowService
{
    private readonly IReadOnlyList<IFilePreviewProvider> _providers;
    // One open preview per file path. Opening the same file again brings the existing window to the front.
    private readonly Dictionary<string, Window> _openPreviews = new(StringComparer.OrdinalIgnoreCase);

    public PreviewWindowService(IReadOnlyList<IFilePreviewProvider> providers)
    {
        _providers = providers;
    }

    public async void Open(string fullPath, Window owner)
    {
        if (_openPreviews.TryGetValue(fullPath, out var existing))
        {
            Activate(existing);
            return;
        }

        var window = new Window
        {
            Title = Path.GetFileName(fullPath),
            Owner = owner,
            Width = 800,
            Height = 600,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Background = (Brush)owner.FindResource("CardBrush")
        };

        var root = new DockPanel { Margin = new Thickness(12) };
        var pathText = new TextBlock
        {
            Text = fullPath,
            Foreground = (Brush)owner.FindResource("TextMutedBrush"),
            TextTrimming = TextTrimming.CharacterEllipsis,
            Margin = new Thickness(0, 0, 0, 8)
        };
        DockPanel.SetDock(pathText, Dock.Top);
        root.Children.Add(pathText);

        window.Content = root;
        _openPreviews[fullPath] = window;
        window.Closed += (_, _) => _openPreviews.Remove(fullPath);
        window.Show();

        if (!File.Exists(fullPath))
        {
            root.Children.Add(Message("The file no longer exists or cannot be accessed.", owner));
            return;
        }

        var extension = Path.GetExtension(fullPath);
        var provider = _providers.FirstOrDefault(p => p.CanPreview(extension));

        if (provider is null)
        {
            root.Children.Add(UnsupportedPanel(fullPath, owner));
            return;
        }

        try
        {
            var content = await provider.CreateAsync(fullPath, CancellationToken.None);
            root.Children.Add(content);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            root.Children.Add(Message($"Preview failed: {ex.Message}", owner));
        }
    }

    /// <summary>Closes every open preview window. Used by Reset.</summary>
    public void CloseAll()
    {
        // Copy first: closing a window removes it from the dictionary.
        foreach (var window in _openPreviews.Values.ToList())
        {
            window.Close();
        }

        _openPreviews.Clear();
    }

    private static void Activate(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Show();
        window.Topmost = true;
        window.Topmost = false;
        window.Activate();
        window.Focus();
    }

    private static UIElement Message(string text, Window owner) => new TextBlock
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Foreground = (Brush)owner.FindResource("TextMutedBrush"),
        VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = HorizontalAlignment.Center
    };

    private static UIElement UnsupportedPanel(string fullPath, Window owner)
    {
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        panel.Children.Add(new TextBlock
        {
            Text = "Preview is not supported for this file type.",
            Margin = new Thickness(0, 0, 0, 12),
            Foreground = (Brush)owner.FindResource("TextMutedBrush")
        });

        var open = new Button { Content = "Open File", Style = (Style)owner.FindResource("SecondaryButton"), Margin = new Thickness(0, 0, 0, 8) };
        open.Click += (_, _) => OpenPath(fullPath);
        panel.Children.Add(open);

        var folder = new Button { Content = "Open Containing Folder", Style = (Style)owner.FindResource("SecondaryButton") };
        folder.Click += (_, _) => OpenPath(Path.GetDirectoryName(fullPath) ?? fullPath);
        panel.Children.Add(folder);

        return panel;
    }

    private static void OpenPath(string path)
    {
        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
    }
}
