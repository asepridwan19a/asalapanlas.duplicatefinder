using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using Asalapanlas.DuplicateFinder.Application.Interfaces;
using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Wpf.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Asalapanlas.DuplicateFinder.Wpf.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private const string AllExtensions = "All";

    private readonly IDuplicateFinderService _finder;
    private readonly IJsonReportService _reportService;
    private readonly IFileDialogService _dialogs;
    private readonly ThemeService _theme;
    private readonly string _defaultOutputFolder;
    private readonly List<DuplicateCategoryViewModel> _allCategories = new();
    private CancellationTokenSource? _scanCts;
    private ScanResult? _lastResult;
    private bool _suppressFilter;
    private bool _suppressRowRebuild;

    public MainViewModel(IDuplicateFinderService finder, IJsonReportService reportService, IFileDialogService dialogs, ThemeService theme)
    {
        _finder = finder;
        _reportService = reportService;
        _dialogs = dialogs;
        _theme = theme;

        _defaultOutputFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        OutputFilePath = Path.Combine(_defaultOutputFolder, _reportService.BuildFileName(DateTime.Now));
        ExtensionFilters.Add(AllExtensions);
        SelectedExtension = AllExtensions;
        _theme.ThemeChanged += (_, _) => OnPropertyChanged(nameof(IsDarkTheme));
    }

    public ObservableCollection<DuplicateCategoryViewModel> Categories { get; } = new();

    /// <summary>
    /// Flat list of visible rows (category, group, file) for the results ListBox. Only expanded groups contribute
    /// their files, and the ListBox virtualizes this list, so the UI never holds rows that are off screen.
    /// </summary>
    public List<object> Rows { get; private set; } = new();

    /// <summary>Raised when Reset runs, so the view can close windows it opened (for example, file previews).</summary>
    public event EventHandler? ResetRequested;

    public ObservableCollection<string> ExtensionFilters { get; } = new();

    /// <summary>Bound to the theme toggle. True = dark palette.</summary>
    public bool IsDarkTheme
    {
        get => _theme.IsDark;
        set
        {
            if (_theme.IsDark == value)
            {
                return;
            }

            _theme.SetUserChoice(value);
            OnPropertyChanged();
        }
    }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
    [NotifyCanExecuteChangedFor(nameof(ResetCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadPreviousCommand))]
    [NotifyCanExecuteChangedFor(nameof(BrowseFolderCommand))]
    [NotifyCanExecuteChangedFor(nameof(BrowseOutputCommand))]
    [NotifyPropertyChangedFor(nameof(CanEditInputs))]
    private bool _isScanning;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    private string _sourceFolder = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    private string _outputFilePath = string.Empty;

    [ObservableProperty]
    private string _status = "Ready";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private int _totalFiles;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowNoDuplicates))]
    private int _duplicateGroups;

    [ObservableProperty]
    private int _duplicateFiles;

    [ObservableProperty]
    private int _unreadableItems;

    [ObservableProperty]
    private string _scanDuration = "-";

    [ObservableProperty]
    private string _sourceLabel = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResults))]
    [NotifyPropertyChangedFor(nameof(ShowNoDuplicates))]
    private bool _hasScanResult;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedExtension = AllExtensions;

    public bool CanEditInputs => !IsScanning;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public bool HasResults => HasScanResult;

    /// <summary>True only after a scan or load finished and found no duplicate groups.</summary>
    public bool ShowNoDuplicates => HasScanResult && DuplicateGroups == 0;

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    partial void OnSelectedExtensionChanged(string value) => ApplyFilters();

    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task ScanAsync()
    {
        ErrorMessage = string.Empty;

        var folderError = ValidateSourceFolder(SourceFolder);
        if (folderError is not null)
        {
            ErrorMessage = folderError;
            return;
        }

        var outputFolder = Path.GetDirectoryName(OutputFilePath) ?? string.Empty;
        var outputError = _reportService.ValidateOutputFolder(outputFolder);
        if (outputError is not null)
        {
            ErrorMessage = outputError;
            return;
        }

        _scanCts = new CancellationTokenSource();
        IsScanning = true;
        Status = "Scanning...";
        ProgressText = "Starting...";
        var stopwatch = Stopwatch.StartNew();

        try
        {
            var progress = new Progress<ScanProgress>(p =>
            {
                ProgressText = p.FilesChecked is { } files
                    ? $"{p.Status}  Files: {files:N0}" + (p.FoldersChecked is { } folders ? $"  Folders: {folders:N0}" : string.Empty)
                    : p.Status;
            });

            var result = await _finder.RunAsync(SourceFolder, progress, _scanCts.Token);
            stopwatch.Stop();

            // Save before showing: the report is written only after a successful scan.
            await _reportService.SaveToFileAsync(result, OutputFilePath, CancellationToken.None);

            ShowResult(result, $"Scanned: {SourceFolder}", stopwatch.Elapsed);
            Status = $"Scan completed. Report saved to {OutputFilePath}";
        }
        catch (OperationCanceledException)
        {
            Status = "Scan cancelled.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Scan failed: {ex.Message}";
            Status = "Scan failed.";
        }
        finally
        {
            stopwatch.Stop();
            _scanCts.Dispose();
            _scanCts = null;
            IsScanning = false;
            ProgressText = string.Empty;
        }
    }

    private bool CanStartScan() => !IsScanning && !string.IsNullOrWhiteSpace(SourceFolder) && !string.IsNullOrWhiteSpace(OutputFilePath);

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void Cancel() => _scanCts?.Cancel();

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private void BrowseFolder()
    {
        var picked = _dialogs.PickFolder(SourceFolder);
        if (picked is not null)
        {
            SourceFolder = picked;
            ErrorMessage = string.Empty;
        }
    }

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private void BrowseOutput()
    {
        var picked = _dialogs.PickSaveFile(Path.GetFileName(OutputFilePath), Path.GetDirectoryName(OutputFilePath));
        if (picked is not null)
        {
            OutputFilePath = picked;
            ErrorMessage = string.Empty;
        }
    }

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private void Reset()
    {
        SourceFolder = string.Empty;
        OutputFilePath = Path.Combine(_defaultOutputFolder, _reportService.BuildFileName(DateTime.Now));
        ErrorMessage = string.Empty;
        Status = "Ready";
        ProgressText = string.Empty;
        ClearResults();
        ResetRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand(CanExecute = nameof(CanEditInputs))]
    private async Task LoadPreviousAsync()
    {
        var path = _dialogs.PickOpenFile();
        if (path is null)
        {
            return;
        }

        ErrorMessage = string.Empty;
        try
        {
            var result = await _reportService.LoadAsync(path, CancellationToken.None);
            ShowResult(result, $"Loaded from previous scan: {path}", null);
            Status = $"Loaded previous result from {path}";
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            ErrorMessage = $"Could not load the file: {ex.Message}";
        }
    }

    private void ShowResult(ScanResult result, string source, TimeSpan? duration)
    {
        _lastResult = result;
        SourceLabel = source;
        TotalFiles = result.Summary.TotalFiles;
        // By Exact (SHA-256) is the only criterion that proves identical content, so it drives the summary.
        DuplicateGroups = result.Summary.TotalDuplicateGroupsExact;
        DuplicateFiles = result.Summary.TotalDuplicateExact;
        UnreadableItems = result.ScanErrors.Count;
        ScanDuration = duration is { } d ? $"{d.TotalSeconds:0.0} s" : "-";

        // Rebuild the extension list from the actual results.
        ExtensionFilters.Clear();
        ExtensionFilters.Add(AllExtensions);
        foreach (var ext in AllFiles(result).Select(f => f.FileType).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(e => e, StringComparer.OrdinalIgnoreCase))
        {
            ExtensionFilters.Add(ext);
        }

        _suppressFilter = true;
        SelectedExtension = AllExtensions;
        SearchText = string.Empty;
        _suppressFilter = false;

        BuildGroups(result);
        HasScanResult = true;
    }

    private void BuildGroups(ScanResult result)
    {
        _allCategories.Clear();

        var byName = result.DuplicateNames
            .Select(g => new DuplicateGroupViewModel(Path.GetFileNameWithoutExtension(g.FileName) is { Length: > 0 } n ? n : g.FileName, g.Files));
        var bySize = result.DuplicateSizes
            .Select(g => new DuplicateGroupViewModel($"{g.Size:N0} bytes", g.Files));
        var byExact = result.DuplicateExact
            .Select(g => new DuplicateGroupViewModel(g.Hash, g.Files));

        _allCategories.Add(new DuplicateCategoryViewModel("Name", byName));
        _allCategories.Add(new DuplicateCategoryViewModel("Size", bySize));
        _allCategories.Add(new DuplicateCategoryViewModel("Exact", byExact));

        foreach (var category in _allCategories)
        {
            category.ExpandedChanged += OnExpandedChanged;
            foreach (var group in category.AllGroups)
            {
                group.ExpandedChanged += OnExpandedChanged;
            }
        }

        ApplyFilters();
    }
    /// <summary>
    /// Rebuilds the visible groups from the full result list, applying search text and extension filter.
    /// Groups are reused, so their expanded state is kept across filter changes.
    /// </summary>
    private void ApplyFilters()
    {
        if (_lastResult is null || _suppressFilter)
        {
            return;
        }

        var text = SearchText.Trim();
        var extension = SelectedExtension;

        bool Matches(FileInfoModel file) =>
            (extension == AllExtensions || string.Equals(file.FileType, extension, StringComparison.OrdinalIgnoreCase))
            && (text.Length == 0
                || file.FullName.Contains(text, StringComparison.OrdinalIgnoreCase)
                || file.Location.Contains(text, StringComparison.OrdinalIgnoreCase));

        Categories.Clear();
        foreach (var category in _allCategories)
        {
            category.ApplyFilter(Matches);
            if (category.FileCount > 0)
            {
                Categories.Add(category);
            }
        }

        RebuildRows();
    }

    [RelayCommand]
    private void ExpandAll() => SetAllExpanded(true);

    [RelayCommand]
    private void CollapseAll() => SetAllExpanded(false);

    // Changes many groups at once, so the row list is rebuilt a single time at the end.
    private void SetAllExpanded(bool expanded)
    {
        _suppressRowRebuild = true;
        try
        {
            foreach (var category in Categories)
            {
                category.IsExpanded = expanded;
                foreach (var group in category.Groups)
                {
                    group.IsExpanded = expanded;
                }
            }
        }
        finally
        {
            _suppressRowRebuild = false;
        }

        RebuildRows();
    }

    private void OnExpandedChanged(object? sender, EventArgs e)
    {
        if (!_suppressRowRebuild)
        {
            RebuildRows();
        }
    }

    private void RebuildRows()
    {
        var rows = new List<object>();
        foreach (var category in Categories)
        {
            rows.Add(category);
            if (!category.IsExpanded)
            {
                continue;
            }

            foreach (var group in category.Groups)
            {
                rows.Add(group);
                if (group.IsExpanded)
                {
                    rows.AddRange(group.Files);
                }
            }
        }

        Rows = rows;
        OnPropertyChanged(nameof(Rows));
    }

    private static IEnumerable<FileInfoModel> AllFiles(ScanResult result)
        => result.DuplicateNames.SelectMany(g => g.Files)
            .Concat(result.DuplicateSizes.SelectMany(g => g.Files))
            .Concat(result.DuplicateExact.SelectMany(g => g.Files));

    private void ClearResults()
    {
        _lastResult = null;
        HasScanResult = false;
        SourceLabel = string.Empty;
        TotalFiles = 0;
        DuplicateGroups = 0;
        DuplicateFiles = 0;
        UnreadableItems = 0;
        ScanDuration = "-";
        _suppressFilter = true;
        SearchText = string.Empty;
        SelectedExtension = AllExtensions;
        _suppressFilter = false;
        ExtensionFilters.Clear();
        ExtensionFilters.Add(AllExtensions);
        _allCategories.Clear();
        Categories.Clear();
        RebuildRows();
    }

    private static string? ValidateSourceFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return "Please select a source folder.";
        }

        return Directory.Exists(folder) ? null : $"Folder not found: {folder}";
    }
}