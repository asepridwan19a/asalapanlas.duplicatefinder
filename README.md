# Duplicate File Finder

A .NET 10 tool that finds duplicate files in a folder tree. It compares files in three steps: by **name**, by **size**, and by **SHA-256 hash** (exact content match). Results are shown in the console and saved as a JSON report.

## Table of Contents

- [Features](#features)
- [Projects](#projects)
- [Requirements](#requirements)
- [Getting Started](#getting-started)
- [How It Works](#how-it-works)
- [Report Format](#report-format)
- [Development](#development)

---

## Features

- Scans a folder tree iteratively (safe for deep trees).
- Skips symbolic links and junctions so a link cannot loop back to a parent folder.
- Records inaccessible folders and files as scan errors instead of stopping the scan.
- Hashes files with streaming reads, so large files are not loaded into memory.
- Reports progress while scanning and hashing.
- Saves a JSON report with a timestamped file name.

## Projects

| Project | Purpose |
|---------|---------|
| `asalapanlas.duplicatefinder.shared` | Models shared by all projects (scan results, summaries, groups). |
| `asalapanlas.duplicatefinder.application` | Service interfaces. |
| `asalapanlas.duplicatefinder.infrastructure` | Scanner, hashing, duplicate detection, and JSON report services. |
| `asalapanlas.duplicatefinder.console` | Console app (entry point: `Program.cs`). |
| `asalapanlas.duplicatefinder.wpf` | WPF desktop app (Windows only). |
| `asalapanlas.duplicatefinder.tests` | xUnit tests. |

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Windows (required for the WPF project; the console app and tests also run on other platforms that support .NET 10)

## Getting Started

```powershell
git clone https://github.com/asepridwan19a/asalapanlas.duplicatefinder.git
cd asalapanlas.duplicatefinder
dotnet build asalapanlas.duplicatefinder.slnx
```

### Run the console app

```powershell
dotnet run --project asalapanlas.duplicatefinder.console
```

The app asks for:

1. **Target folder** - the folder to scan.
2. **Output folder** - where the JSON report is saved.

After each scan it shows a summary and a table of duplicates. Choose whether to run another search or exit.

### Run the WPF app

```powershell
dotnet run --project asalapanlas.duplicatefinder.wpf
```

### Run the tests

```powershell
dotnet test asalapanlas.duplicatefinder.tests
```

## How It Works

```mermaid
flowchart LR
    A[Target folder] --> B[Scan files]
    B --> C{Group by name}
    B --> D{Group by size}
    D --> E[SHA-256 hash of same-size files]
    E --> F{Group by hash}
    C --> G[Summary and JSON report]
    D --> G
    F --> G
```

| Step | Service | Notes |
|------|---------|-------|
| Scan | `FileScannerService` | Iterative walk; skips reparse points; collects access errors. |
| Hash | `FileHashService` | SHA-256 on streamed files; bounded parallelism (up to 4). |
| Detect | `DuplicateDetectionService` | Pure LINQ grouping; no I/O. |
| Report | `JsonReportService` | Saves and loads the JSON report. |

## Report Format

Reports are saved as `duplicate-scan_<yyyyMMdd>_<HHmmss>_<fff>.json`. The file contains:

- `summary` - total files and duplicate counts for each comparison (name, size, exact).
- Duplicate groups by name, by size, and by exact hash, each listing file locations.
- Scan errors for files or folders that could not be read.

Sample reports are in `asalapanlas.duplicatefinder.console/SampleOutput/`, and sample input is in `asalapanlas.duplicatefinder.console/SampleData/`.

## Development

- Coding rules: [.github/copilot-instructions.md](.github/copilot-instructions.md) and [.github/instructions/csharp.instructions.md](.github/instructions/csharp.instructions.md).
- CI: [.github/workflows/ci.yml](.github/workflows/ci.yml) builds the solution and runs the tests on every push and pull request to `dev`, `main`, or `master`.
- Commit messages follow the format in [.github/skills/commit/SKILL.md](.github/skills/commit/SKILL.md).
