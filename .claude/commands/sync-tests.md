---
allowed-tools: Read, Edit, Write, Glob, Grep, Bash(dotnet test:*), Bash(dotnet build:*), Bash(git diff:*), Bash(git log:*)
description: Audit EDAI.Tests, update stale tests, delete tests for removed code, and add missing coverage for new behaviour
---

## Task
Bring EDAI.Tests fully in sync with the current codebase: fix broken tests, delete tests for deleted classes, and add tests for any new or changed behaviour that lacks coverage.

## Context
- Current test files: !`git ls-files EDAI.Tests/`
- Recently deleted source files: !`git diff HEAD~10 --name-only --diff-filter=D`
- Recently modified source files: !`git diff HEAD~10 --name-only --diff-filter=M`
- Recently added source files: !`git diff HEAD~10 --name-only --diff-filter=A`
- Current test run: !`dotnet test EDAI.Tests/EDAI.Tests.csproj --no-build --logger "console;verbosity=normal" 2>&1 | tail -60`

## Instructions

Work through these steps in order. Build the solution and run all tests before making changes so you know the current baseline.

### Step 1 — Delete tests for removed code
For every source file in the "deleted" list: find the matching test file under EDAI.Tests/ and delete it. A test file that exercises code that no longer exists must be removed entirely — do not leave stub or empty files.

### Step 2 — Fix failing tests
For every failing test from the test run output: read the test and the source it exercises. Fix the test to match the current behaviour. Never delete a test just because it is inconvenient to fix — only delete when the tested code itself is gone.

### Step 3 — Update tests for changed behaviour
For every source file in the "modified" list that has a corresponding test file: read both files. For each public method whose signature, parameters, return type, or behaviour changed: update the relevant test(s) to reflect the new contract. Add test cases for new code paths introduced by the change.

### Step 4 — Add tests for new code
For every source file in the "added" list: create a corresponding test file under EDAI.Tests/ in the matching subdirectory (e.g. `EDAI.Core/Pipeline/Foo.cs` → `EDAI.Tests/Pipeline/FooTests.cs`). Cover:
- Happy path for every public method
- Key error / edge cases (null inputs, empty collections, boundary values)
- Any invariant called out in CLAUDE.md (cooldown logic, FK delete ordering, etc.)

### Step 5 — Audit coverage gaps on unchanged files
Scan every public class in EDAI.Core and EDAI.Data. If a class has no test file and its behaviour is unit-testable (pure logic, no WPF, no EF migrations), create one covering the core paths.

Skip classes that are:
- WPF controls, ViewModels, or code-behind (UI is tested manually)
- EF migration files
- DI registrations (App.xaml.cs BuildServiceProvider)

### Step 6 — Build and run
After all edits, run `dotnet build` and `dotnet test`. Fix any compilation errors or newly failing tests before finishing.

### Rules
- Test files mirror the source structure: `EDAI.Tests/<Subdirectory>/<ClassNameTests>.cs`
- Use xUnit (`[Fact]`, `[Theory]`). No MSTest or NUnit.
- No mocking the database — use real in-memory or SQLite where DB interaction is needed.
- Test method names: `MethodName_Condition_ExpectedBehaviour` (e.g. `IsCooldownActive_WithinWindow_ReturnsTrue`).
- One class per file; `namespace` matches the source namespace with `.Tests` appended.
- Keep tests focused and fast — no Thread.Sleep, no real network calls.
