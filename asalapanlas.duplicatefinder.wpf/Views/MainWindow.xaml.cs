using System.Windows;
using System.Windows.Controls;
using Asalapanlas.DuplicateFinder.Wpf.Services.Previews;
using Asalapanlas.DuplicateFinder.Wpf.ViewModels;

namespace Asalapanlas.DuplicateFinder.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly PreviewWindowService _previews = new(
    [
        new ImagePreviewProvider(),
        new TextPreviewProvider(),
        new VideoPreviewProvider()
    ]);

    public MainWindow()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is MainViewModel oldVm)
            {
                oldVm.ResetRequested -= OnResetRequested;
            }

            if (e.NewValue is MainViewModel newVm)
            {
                newVm.ResetRequested += OnResetRequested;
            }
        };
    }

    // Reset closes every window opened from the results, such as file previews.
    private void OnResetRequested(object? sender, EventArgs e) => _previews.CloseAll();

    private void ExpandAll_Click(object sender, RoutedEventArgs e) => SetAllExpanded(true);

    private void CollapseAll_Click(object sender, RoutedEventArgs e) => SetAllExpanded(false);

    // Expand/Collapse applies to the category level and to the group level under it.
    private void SetAllExpanded(bool expanded)
    {
        if (DataContext is MainViewModel vm)
        {
            foreach (var category in vm.Categories)
            {
                category.IsExpanded = expanded;
                foreach (var group in category.Groups)
                {
                    group.IsExpanded = expanded;
                }
            }
        }
    }

    // Opens the preview for the file whose name was clicked. The file is taken from the row's DataContext.
    private void FileName_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Asalapanlas.DuplicateFinder.Shared.Models.FileInfoModel file })
        {
            _previews.Open(file.Location, this);
        }
    }
}
