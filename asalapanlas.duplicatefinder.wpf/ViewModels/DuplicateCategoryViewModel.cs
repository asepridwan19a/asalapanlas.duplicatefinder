using System.Collections.ObjectModel;
using Asalapanlas.DuplicateFinder.Shared.Models;
using CommunityToolkit.Mvvm.ComponentModel;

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

    public ObservableCollection<DuplicateGroupViewModel> Groups { get; } = new();

    public int FileCount => Groups.Sum(g => g.FileCount);

    public string DisplayTitle => $"By {Name} : {FileCount:N0} files - {SizeFormatter.FormatTotal(TotalBytes)} total";

    private long TotalBytes => Groups.Sum(g => g.Files.Sum(f => f.Size));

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