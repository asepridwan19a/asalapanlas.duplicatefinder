# Project Rules - Duplicate File Finder

Desktop tool (.NET 10) that finds duplicate files in a folder tree by name, size, and SHA-256 hash. Two front ends share the same core: a console app and a WPF app (Windows).

## Structure

| Project | Role |
|---------|------|
| `asalapanlas.duplicatefinder.shared` | Models and DTOs (`Models/`). No logic. |
| `asalapanlas.duplicatefinder.application` | Service interfaces (`Interfaces/`). |
| `asalapanlas.duplicatefinder.infrastructure` | File I/O, hashing, detection, JSON report (`Services/`). |
| `asalapanlas.duplicatefinder.console` | Console entry point and UI (`ConsoleUI/`). |
| `asalapanlas.duplicatefinder.wpf` | WPF app (MVVM: `ViewModels/`, `Views/`, `Services/`). |
| `asalapanlas.duplicatefinder.tests` | xUnit tests. |

Dependencies point inward: Shared <- Application <- Infrastructure <- UI (console, WPF).

## Code Quality

- Follow the rules in `.github/instructions/csharp.instructions.md`.
- Reuse existing services and models; do not duplicate helpers.
- Keep changes small and focused. No dead code or TODO stubs.
- Add or update xUnit tests for changed logic and run them.

## Rules

- Do not put file I/O or UI code in `Shared` or `Application`.
- Scans must not share mutable state between runs.
- Do not follow symbolic links or junctions during a scan (avoids loops).
- Keep the scanner iterative and hashing streamed (no full file loaded into memory).
- Do not log or commit personal file paths from real scans. Use `SampleData/` for examples.
- Do not commit `bin/`, `obj/`, `.vs/`, or `TestResults/`.

## Workflows (skills)

- `/fix-bug`: fix a bug test-first.
- `/review`: review uncommitted changes.
- `/commit`: commit changes with the project message format.

## Meta

- Be brief: show the change, skip restating the task.
