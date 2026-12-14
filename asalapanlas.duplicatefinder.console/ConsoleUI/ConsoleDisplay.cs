using Asalapanlas.DuplicateFinder.Shared.Models;

namespace Asalapanlas.DuplicateFinder.ConsoleApp.ConsoleUI;

/// <summary>All console input and output. Contains no scanning or grouping logic.</summary>
public sealed class ConsoleDisplay
{
    private const int PageSize = 20;
    private const int StatusLineWidth = 100;
    private readonly object _writeLock = new();

    public string PromptTargetFolder()
    {
        while (true)
        {
            var input = ReadPath("Enter the target folder to scan: ");

            if (string.IsNullOrWhiteSpace(input))
            {
                ShowError("Target folder cannot be empty. Please try again.");
                continue;
            }

            if (!Directory.Exists(input))
            {
                ShowError($"Folder not found: \"{input}\". Please try again.");
                continue;
            }

            return Path.GetFullPath(input);
        }
    }

    public string PromptOutputFolder(Func<string, string?> validate)
    {
        while (true)
        {
            var input = ReadPath("Enter the output folder for the JSON report: ");

            if (string.IsNullOrWhiteSpace(input))
            {
                ShowError("Output folder cannot be empty. Please try again.");
                continue;
            }

            var fullPath = Path.GetFullPath(input);
            var error = validate(fullPath);

            if (error is null)
            {
                return fullPath;
            }

            ShowError(error);
        }
    }

    public bool PromptRepeatSearch()
    {
        Console.WriteLine();
        Console.WriteLine("Do you want to perform another search?");
        Console.WriteLine("  [1] Yes - Start New Search");
        Console.WriteLine("  [2] No - Exit Application");

        while (true)
        {
            Console.Write("Choice (1/2): ");
            var choice = Console.ReadLine();

            // Null means the input stream was closed; exit instead of looping forever.
            if (choice is null)
            {
                return false;
            }

            switch (choice.Trim())
            {
                case "1":
                    return true;
                case "2":
                    return false;
                default:
                    ShowError("Invalid choice. Enter 1 or 2.");
                    break;
            }
        }
    }

    public void ShowProgress(ScanProgress progress)
    {
        var parts = new List<string> { progress.Status };

        if (progress.FilesChecked is { } files)
        {
            parts.Add($"Files: {files:N0}");
        }

        if (progress.FoldersChecked is { } folders)
        {
            parts.Add($"Folders: {folders:N0}");
        }

        var line = string.Join("  |  ", parts);

        lock (_writeLock)
        {
            Console.Write("\r" + line.PadRight(StatusLineWidth));
        }
    }

    public void CompleteProgressLine()
    {
        lock (_writeLock)
        {
            Console.Write("\r" + new string(' ', StatusLineWidth) + "\r");
        }
    }

    public void ShowSummary(ScanResult result, string reportPath)
    {
        var s = result.Summary;

        Console.WriteLine();
        Console.WriteLine("=== Search Result Summary ===");
        // Headline figures use SHA-256 exact matches, the same numbers the WPF summary cards show.
        Console.WriteLine($"Total files scanned           : {s.TotalFiles:N0}");
        Console.WriteLine($"Duplicate groups (SHA-256)    : {s.HeadlineGroups:N0}");
        Console.WriteLine($"Extra copies (SHA-256)        : {s.HeadlineExtraCopies:N0} file(s) can be removed");
        Console.WriteLine($"Candidates by name            : {s.TotalDuplicateByName:N0} extra file(s) in {s.TotalDuplicateGroupsByName:N0} group(s)");
        Console.WriteLine($"Candidates by size            : {s.TotalDuplicateBySize:N0} extra file(s) in {s.TotalDuplicateGroupsBySize:N0} group(s)");
        Console.WriteLine($"Items that could not be read  : {result.ScanErrors.Count:N0}");
        Console.WriteLine($"JSON report saved to          : {reportPath}");
    }

    public void ShowDuplicateTable(ScanResult result)
    {
        var rows = BuildRows(result);

        if (rows.Count == 0)
        {
            Console.WriteLine();
            Console.WriteLine("No duplicate files found.");
            return;
        }

        var totalPages = (int)Math.Ceiling(rows.Count / (double)PageSize);
        var page = 0;

        Console.WriteLine();
        Console.WriteLine($"Duplicate details: {rows.Count:N0} row(s). Press [Enter] for the next page, or [q] to stop.");

        while (true)
        {
            var pageRows = rows.Skip(page * PageSize).Take(PageSize).ToList();
            PrintTable(pageRows, page + 1, totalPages);

            if (page + 1 >= totalPages)
            {
                break;
            }

            Console.Write("Next? ");
            if (string.Equals(Console.ReadLine()?.Trim(), "q", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            page++;
        }

        Console.WriteLine("All details are kept in the JSON report.");
    }

    public void ShowMessage(string message)
    {
        Console.WriteLine(message);
    }

    public void ShowError(string message)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Error.WriteLine($"[ERROR] {message}");
        Console.ForegroundColor = previous;
    }

    public void ShowExitMessage()
    {
        Console.WriteLine();
        Console.WriteLine("Thank you for using Duplicate File Finder. The application has exited.");
    }

    private static string ReadPath(string prompt)
    {
        Console.Write(prompt);
        var line = Console.ReadLine() ?? throw new EndOfStreamException("Input stream was closed.");
        // Trim surrounding quotes that Windows Explorer adds when copying paths.
        return line.Trim().Trim('"');
    }

    private static List<DuplicateRow> BuildRows(ScanResult result)
    {
        var rows = new List<DuplicateRow>();

        foreach (var group in result.DuplicateNames)
        {
            rows.AddRange(group.Files.Select(f => new DuplicateRow(f, "Name")));
        }

        foreach (var group in result.DuplicateSizes)
        {
            rows.AddRange(group.Files.Select(f => new DuplicateRow(f, "Size")));
        }

        foreach (var group in result.DuplicateExact)
        {
            rows.AddRange(group.Files.Select(f => new DuplicateRow(f, "Exact")));
        }

        return rows;
    }

    private static void PrintTable(IReadOnlyList<DuplicateRow> rows, int pageNumber, int totalPages)
    {
        const string headerFormat = "{0,-40} {1,-60} {2,15} {3,-10} {4,-8}";
        var header = string.Format(headerFormat, "Filename", "Location", "Size (bytes)", "File Type", "Category");
        var separator = new string('-', header.Length);

        Console.WriteLine();
        Console.WriteLine($"Page {pageNumber}/{totalPages}");
        Console.WriteLine(header);
        Console.WriteLine(separator);

        foreach (var row in rows)
        {
            Console.WriteLine(
                string.Format(
                    headerFormat,
                    Truncate(row.File.FullName, 40),
                    Truncate(row.File.Location, 60),
                    row.File.Size.ToString("N0"),
                    Truncate(row.File.FileType, 10),
                    row.Category));
        }

        Console.WriteLine(separator);
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : string.Concat(value.AsSpan(0, maxLength - 3), "...");

    private sealed record DuplicateRow(FileInfoModel File, string Category);
}
