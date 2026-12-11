using Asalapanlas.DuplicateFinder.ConsoleApp.ConsoleUI;
using Asalapanlas.DuplicateFinder.Shared.Models;
using Asalapanlas.DuplicateFinder.Infrastructure.Services;
using Asalapanlas.DuplicateFinder.Application.Interfaces;

// Composition root: services are created once and passed in explicitly.
// Each search creates no shared mutable state, so previous results never leak into the next run.
IDuplicateFinderService finder = new DuplicateFinderService(
    new FileScannerService(),
    new FileHashService(),
    new DuplicateDetectionService());
IJsonReportService reportService = new JsonReportService();
var display = new ConsoleDisplay();

using var appCts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    appCts.Cancel();
};

Console.WriteLine("=== Duplicate File Finder ===");

var keepRunning = true;
while (keepRunning && !appCts.IsCancellationRequested)
{
    try
    {
        var targetFolder = display.PromptTargetFolder();
        var outputFolder = display.PromptOutputFolder(reportService.ValidateOutputFolder);

        Console.WriteLine();
        Console.WriteLine($"Starting scan: {targetFolder}");

        var progress = new Progress<ScanProgress>(display.ShowProgress);
        var result = await finder.RunAsync(targetFolder, progress, appCts.Token);
        display.CompleteProgressLine();

        var reportPath = await reportService.SaveAsync(result, outputFolder, appCts.Token);

        display.ShowSummary(result, reportPath);
        display.ShowDuplicateTable(result);

        keepRunning = display.PromptRepeatSearch();
    }
    catch (OperationCanceledException)
    {
        display.CompleteProgressLine();
        display.ShowMessage("Process cancelled by user.");
        keepRunning = false;
    }
    catch (Exception ex)
    {
        display.CompleteProgressLine();
        display.ShowError($"Unexpected error: {ex.Message}");
        keepRunning = display.PromptRepeatSearch();
    }
}

display.ShowExitMessage();
