using System.Collections.ObjectModel;
using Asalapanlas.DuplicateFinder.Shared.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Asalapanlas.DuplicateFinder.Wpf.ViewModels;

/// <summary>Level 2 of the tree: one duplicate group (a name, a size, or a hash) with its files.</summary>
public sealed partial class DuplicateGroupViewModel : ObservableObject
{
    private readonly List<FileInfoModel> _allFiles;

    [ObservableProperty]
    private bool _isExpanded;

    public DuplicateGroupViewModel(string label, IEnumerable<FileInfoModel> files)
    {
        Label = label;
        _allFiles = files.ToList();
        Files = new ObservableCollection<FileInfoModel>(_allFiles);
    }

    public string Label { get; }

    public ObservableCollection<FileInfoModel> Files { get; }

    public int FileCount => Files.Count;

    /// <summary>Header text: label, visible file count, and total size of the visible files in megabytes.</summary>
    public string DisplayTitle => $"{Label} : {FileCount:N0} files - {SizeFormatter.FormatTotal(Files.Sum(f => f.Size))}";

    public void ApplyFilter(Func<FileInfoModel, bool> predicate)
    {
        Files.Clear();
        foreach (var file in _allFiles)
        {
            if (predicate(file))
            {
                Files.Add(file);
            }
        }

        OnPropertyChanged(nameof(FileCount));
        OnPropertyChanged(nameof(DisplayTitle));
    }
}