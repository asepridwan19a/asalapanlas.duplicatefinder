---
name: review
description: "Review uncommitted changes for bugs, security, and missing tests."
disable-model-invocation: true
---
Review `git --no-pager diff` and `git --no-pager diff --staged`. Report only real issues, highest severity first:

1. Data safety: scans or reports that delete, move, or overwrite user files; following symlinks or junctions.
2. Logic bugs: null/empty input, wrong duplicate grouping, hash or size comparison errors, cancellation not honored.
3. Performance: full file loaded into memory, unbounded parallelism, blocking calls on the UI thread.
4. Rule violations in `.github/copilot-instructions.md` and `.github/instructions/csharp.instructions.md`.
5. Missing tests for changed logic.

Format: `severity | file:line | issue | fix`. Then offer to apply fixes. No praise, no restating code.
