using System.IO;
using Microsoft.Win32;

namespace Asalapanlas.DuplicateFinder.Wpf.Services;

public sealed class FileDialogService : IFileDialogService
{
    public string? PickFolder(string? initialFolder)
    {
        // OpenFolderDialog is part of Microsoft.Win32 in .NET 8+, so no WinForms dependency is needed.
        var dialog = new OpenFolderDialog
        {
            Title = "Select the folder to scan",
            InitialDirectory = initialFolder is { Length: > 0 } && Directory.Exists(initialFolder) ? initialFolder : null
        };

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }

    public string? PickSaveFile(string suggestedFileName, string? initialFolder)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Choose where to save the JSON report",
            FileName = suggestedFileName,
            DefaultExt = ".json",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            InitialDirectory = initialFolder is { Length: > 0 } && Directory.Exists(initialFolder) ? initialFolder : null,
            OverwritePrompt = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? PickOpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "Open a previous scan result",
            DefaultExt = ".json",
            Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
            CheckFileExists = true
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}