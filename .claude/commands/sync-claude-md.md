---
allowed-tools: Read, Edit, Glob, Grep, Bash(git log:*), Bash(git diff:*)
description: Audit CLAUDE.md against the current codebase and update any outdated or missing sections
---

## Task
Audit every section of CLAUDE.md against the current code and bring it fully in sync — updating stale facts, adding missing features, and removing references to deleted code.

## Context
- Current CLAUDE.md: @CLAUDE.md
- Recent commits: !`git log --oneline -25`
- Files changed in last 10 commits: !`git diff HEAD~10 --name-only`

## Instructions

Work through each CLAUDE.md section in order. For every section, read the relevant source files and compare against what is documented.

### 1 — Tech Stack
Check all `.csproj` files for `<PackageReference>` entries. Update the tech stack list for any added or removed packages. Verify listed SDKs match installed versions.

### 2 — Solution Layout
Verify every directory listed under `EDAI.Core/`, `EDAI.UI/`, `EDAI.Data/`, `EDAI.Tests/` still exists. Add any new top-level directories. Remove references to deleted ones.

### 3 — Critical Rules — verify each rule still applies
- **Migrations**: Confirm the manual-migration rule is still the policy (check if any auto-generated migrations exist).
- **DB access via repositories**: Check that no new direct DB calls snuck in outside the allowed exception in App.xaml.cs.
- **DeleteBehavior.Restrict**: Verify EdaiDbContext FK configuration is still Restrict.
- **Button styles**: Check EDAI.Button.Primary usage in new XAML files.
- **Trigger cooldown**: Verify _lastTriggerTimes + _cooldownLock pattern in PipelineOrchestrator.
- **Window shutdown**: Verify OnExplicitShutdown + BeginShutdown pattern in App.xaml.cs / MainWindow.

### 4 — UI Theme Rules
Read App.xaml for current EDAI.Brush.* and EDAI.Form.* resource keys. Update the tables if any keys were added or removed. Verify ApplyAppearance in App.xaml.cs sets all listed keys.

### 5 — Architecture Conventions
- Check INavigationService / NavigationService for any new navigation patterns.
- Check App.xaml.cs BuildServiceProvider for new service registrations — update the "all registrations" note.
- Verify ActionQueue priority enum values (AnnouncementPriority) match the current definition.
- Confirm AI provider routing logic (claude prefix check) in PipelineOrchestrator.SendAiAsync.

### 6 — Pipeline Architecture
Read PipelineOrchestrator, PipelineContext, TriggerMatcher, PromptBuilder, ResponseParser, OutputDispatcher. Update the flow description and key class descriptions for any new stages, renamed properties, or removed steps.

### 7 — EventConfigurationModel Schema
Read EventConfigurationModel.cs. Diff its properties against the table in CLAUDE.md. Add new properties, remove deleted ones, correct changed types or descriptions.

### 8 — Scripting Engine
Read the scripting globals class (ScriptGlobals or equivalent), ScriptResult, the syntax walker, and the permission-gated namespace list. Update CLAUDE.md tables to match.

### 9 — Script Designer
Read ScriptDesignerWindow, CodeSnippetPanel, JsonTextBox, ScriptEditor. Update the three-column layout description, snippet library details, and any new/changed features.

### 10 — Custom Controls
Read EDAI.UI/Controls/. For each control: verify it is listed, the description is accurate, and there are no undocumented new controls.

### 11 — Value Converters
Read EDAI.UI/Converters/. Update the converter list.

### 12 — Preset System
Read PresetImportService, ConfigExportDocument, ConfigExportPayload. Confirm file extension, import behavior, and export format notes are current.

### 13 — Out of Scope
No changes needed unless a scoped item was actually implemented — flag if so.

### Final step
After updating all sections, do a final pass: remove any sentences or table rows that reference deleted classes (check git for D-status files), and confirm the document reads as a coherent whole. Do not reformat sections that are still accurate.
