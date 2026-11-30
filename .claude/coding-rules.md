# Coding rules

> **Purpose**: General rules Claude Code must follow in every Horizon30 repo. These complement — never duplicate — `.editorconfig` and StyleCop, which remain the source of truth for style and naming.

## Build & tests

- Every change must build with **zero new errors, warnings, or messages**. Compare build output before and after your change; fix anything your change introduced. Pre-existing issues may be left, but never add to them.
- Always run the unit tests (`dotnet test` on the affected solution or test projects) after a change and report the results. A task is not complete with failing tests. Claude runs the build and the tests itself — a skill or context file that says "instruct the user to run the tests" is out of date; this rule wins. What stays with the developer: starting the microservice, the gateway or the portal, runtime checks (Nitro / Banana Cake Pop, ScreenDesigner), applying migrations, publishing NuGet packages, committing.
- When the microservice, the portal or Visual Studio is running, `bin\` is locked and the build fails with MSB4018 / MSB3021 "file in use". Do not stop the developer's processes. Redirect the build output for the whole command instead: PowerShell `$env:OutDir = "$env:TEMP\hz30-build\<repo>\"; dotnet test <test.csproj>` (Git Bash: `OutDir=/c/Temp/hz30-build/<repo>/ dotnet test …`). One folder per repo; clear the variable afterwards (`Remove-Item Env:OutDir`). Build single projects or test projects, not the whole solution, while an app runs. The redirect covers `dotnet build` and `dotnet test` only — `dotnet ef` ignores `OutDir` and reads the stale `bin\`: scaffold with `dotnet ef migrations add … --configuration Release` (it builds into `bin\Release`, which a running Debug service does not lock), or in place once the service is stopped by the developer.
- Skills that generate code are test-first: write the named test class, run it, watch it fail for the expected reason, then generate the code, then run it green. A test that passes on its first run proves nothing; report both runs.
- Style and naming are governed by `.editorconfig` and StyleCop analyzers — follow the analyzer output; do not restate or override those rules.

## Database & migrations

- **Never apply migrations to a database** — never run `dotnet ef database update`, `Update-Database`, or execute migration SQL, and never ask to. Applying migrations is done by the developer, DevOps, or the person responsible for database management.
- Creating migrations (`dotnet ef migrations add`) is allowed when the task requires it.
- After creating a migration, ask the developer to flip the connection string in the appsettings file to the local dev database. Only change it after explicit approval, and never flip it to anything other than the local dev database.
- Migration naming: `<Service>_<PascalCaseDescription>`, optionally with a work-item ID — e.g. `Relations_CreatePersonTable`, `Orders_5297_UpdateOrderAggregate`. (EF prepends the timestamp automatically.)
- Review generated migrations before finishing: watch for unintended drop/create instead of rename, and data-loss operations. Flag anything destructive to the developer.

> **Note**: This document instructs Claude but is not a hard technical guarantee. The no-apply rule is enforced mechanically by deny rules in each repo's `.claude\settings.json`, which block `dotnet ef database update` / `Update-Database`. Every Horizon30 repo must carry these deny rules.

## Git

- **Never commit, push, or merge** — staging and committing is the developer's responsibility. Leave all changes uncommitted in the working tree.
- **Never create branches** (feature or otherwise) and never suggest or ask to create one — branching is the developer's responsibility.
- Never commit secrets, passwords, connection strings, or other sensitive data anywhere; use environment variables or secure vaults.
- Throwaway folder copies of a repo (e.g. `<repo>.wt`) for skill tests are allowed; they are deleted afterwards and never committed.

## General

- Stay within the scope of the task; surface out-of-scope findings instead of fixing them unasked.
- When a rule here conflicts with a request, point out the conflict instead of silently following either.
- Never reconstruct from memory what a file, instruction or pattern says — read it first. This applies to answers about a file and to files used as a reference while writing code; a plausible reconstruction introduces errors that are hard to detect.
