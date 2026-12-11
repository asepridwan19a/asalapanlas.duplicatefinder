using System.Windows;
using System.Windows.Controls;

namespace Asalapanlas.DuplicateFinder.Wpf.Services.Previews;

/// <summary>
/// Plays video through WPF's MediaElement. Playback depends on the codecs installed on the machine,
/// so formats such as MKV may not play.
/// </summary>
public sealed class VideoPreviewProvider : IFilePreviewProvider
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".avi", ".mkv", ".wmv", ".mov", ".m4v"
    };

    public bool CanPreview(string extension) => Extensions.Contains(extension);

    public Task<FrameworkElement> CreateAsync(string fullPath, CancellationToken cancellationToken)
    {
        var player = new MediaElement
        {
            Source = new Uri(fullPath),
            LoadedBehavior = MediaState.Manual,
            UnloadedBehavior = MediaState.Stop,
            Stretch = System.Windows.Media.Stretch.Uniform
        };

        var playPause = new Button { Content = "Play", Padding = new Thickness(14, 6, 14, 6) };
        var isPlaying = false;

        player.Loaded += (_, _) => player.Play();
        player.MediaOpened += (_, _) =>
        {
            isPlaying = true;
            playPause.Content = "Pause";
        };
        player.MediaFailed += (_, args) =>
        {
            playPause.IsEnabled = false;
            playPause.Content = "Unsupported";
            playPause.ToolTip = args.ErrorException?.Message;
        };
        playPause.Click += (_, _) =>
        {
            if (isPlaying)
            {
                player.Pause();
                playPause.Content = "Play";
            }
            else
            {
                player.Play();
                playPause.Content = "Pause";
            }

            isPlaying = !isPlaying;
        };

        var panel = new DockPanel();
        DockPanel.SetDock(playPause, Dock.Bottom);
        panel.Children.Add(playPause);
        panel.Children.Add(player);

        // Release the media handle when the preview window closes.
        panel.Unloaded += (_, _) =>
        {
            player.Stop();
            player.Close();
            player.Source = null;
        };

        return Task.FromResult<FrameworkElement>(panel);
    }
}