using System.Collections.ObjectModel;
using Asalapanlas.DuplicateFinder.Shared.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Asalapanlas.DuplicateFinder.Wpf.ViewModels;

/// <summary>Level 1 of the tree: "By Name", "By Size", or "By Exact", with totals over its visible files.</summary>
public sealed partial class DuplicateCategoryViewModel : ObservableObject
{
    private readonly List<DuplicateGroupViewModel> _allGroups;

    [ObservableProperty]
    private bool _isExpanded;

    public DuplicateCategoryViewModel(string name, IEnumerable<DuplicateGroupViewModel> groups)
    {
        Name = name;
        _allGroups = groups.ToList();
        foreach (var group in _allGroups)
        {
            Groups.Add(group);
        }
    }

    public string Name { get; }

    public string Marker => IsExpanded ? "▼" : "▶";

    /// <summary>Every group in this category, including groups hidden by the current filter.</summary>
    public IReadOnlyList<DuplicateGroupViewModel> AllGroups => _allGroups;

    public ObservableCollection<DuplicateGroupViewModel> Groups { get; } = new();

    /// <summary>Raised when IsExpanded changes, so the owner can rebuild the flat row list.</summary>
    public event EventHandler? ExpandedChanged;

    public int FileCount => Groups.Sum(g => g.FileCount);

    public string DisplayTitle => $"By {Name} : {FileCount:N0} files ({Groups.Count:N0} groups) - {SizeFormatter.FormatTotal(TotalBytes)} total";

    private long TotalBytes => Groups.Sum(g => g.Files.Sum(f => f.Size));

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;

    partial void OnIsExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(Marker));
        ExpandedChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ApplyFilter(Func<FileInfoModel, bool> predicate)
    {
        Groups.Clear();
        foreach (var group in _allGroups)
        {
            group.ApplyFilter(predicate);
            if (group.FileCount > 0)
            {
                Groups.Add(group);
            }
        }

        OnPropertyChanged(nameof(FileCount));
        OnPropertyChanged(nameof(DisplayTitle));
    }

}