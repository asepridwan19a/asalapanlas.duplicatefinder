---
name: commit
description: Review pending git changes, split them by concern, and create commits using the project's message format. Use when the user asks to commit changes, or runs /commit with an optional note.
---

# Commit

1. Run `git status --short` and `git --no-pager diff --stat`. Read the full diff only where intent is unclear.
2. If secrets or credentials appear in the changes (`appsettings.Local.json`, `local.settings.json`, connection strings, `Jwt:SigningKey` values, exchange API key or secret, Key Vault secret values, `.env`), stop and warn the user. Do not commit.
3. Unrelated changes must be split into separate commits by concern.
4. Write the message in English, imperative mood, using this format:

   ```
   <type>(<scope>): <summary <= 72 chars>

   - <change description>
   - <change description>
   ```

   - Types: feat, fix, refactor, perf, test, docs, style, chore, build, ci, security.
   - Scopes: api, function, app, infra, exchange, shared, maui, tests, db, docs, deploy, tools, ci.
   - Body: one `- ` item per change. Keep each item short (about 72 chars or less), imperative, with no file lists, no code, and no rationale paragraphs.
   - Exactly one blank line between the title and the body. The last line is always a `- ` item.
   - Trailers are forbidden. Do not add `Co-authored-by`, `Signed-off-by`, `Author:`, or name or email lines. Do not use `git commit -s`.
   - Write the message to a temp file (UTF-8 without BOM) and run `git commit -F <file>` so the blank line is preserved. Delete the temp file afterwards.
5. Run `git add` for the relevant files, then `git commit`. Do not push unless the user asks.

If the user adds a note after the command (for example `/commit fix login retry`), use it as context for the message.

## Example

```
fix(api): reject zero order quantity

- Validate quantity > 0 in the order service
- Add a validation test for zero quantity
```
