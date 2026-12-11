namespace Asalapanlas.DuplicateFinder.Wpf.Services;

/// <summary>Abstraction over WPF and WinForms dialogs so the ViewModel does not depend on UI types.</summary>
public interface IFileDialogService
{
    string? PickFolder(string? initialFolder);

    string? PickSaveFile(string suggestedFileName, string? initialFolder);

    string? PickOpenFile();
}
