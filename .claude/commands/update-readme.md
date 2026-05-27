---
allowed-tools: Bash(git log:*), Bash(git diff:*), Bash(git show:*), Bash(git tag:*), Read, Edit, Glob, Grep
description: Audit README.md against the current codebase and update any outdated or missing sections
---

## Task
Update README.md to reflect the current state of the codebase.

## Context
- Recent commits since last README update: !`git log $(git log --all --oneline -- README.md | head -1 | cut -d' ' -f1)..HEAD --oneline`
- Files changed since last README update: !`git diff $(git log --all --oneline -- README.md | head -1 | cut -d' ' -f1)..HEAD --stat`
- Current README: @README.md
- Current CLAUDE.md: @CLAUDE.md

## Instructions

### Step 1 — Identify what changed
Analyse the commits and file diffs above. Focus on changes visible to users or developers:
- New windows, UI surfaces, or toolbar buttons
- New settings sections or fields
- New pipeline stages, processing types, or routing logic
- New service interfaces or major classes
- New presets, categories, or data files
- Removed features or renamed concepts
- Changed technology stack (new packages, dropped packages)

### Step 2 — Update README.md sections

Work through each section that is out of date. Common areas to check:

**Features list** — add bullet points for new user-facing capabilities; remove or rephrase anything no longer accurate. Each bullet should describe what the feature does for the user, not how it's implemented.

**AI Providers & Costs** — update if new providers, models, or billing details changed. Include typical latency ranges. Link to provider pricing pages (do not hardcode prices — they change).

**Prerequisites** — update if new API keys, runtimes, or OS requirements were added.

**First-Run Setup** — update if the onboarding flow changed (new dialogs, new required steps).

**Application Windows** — add entries for any new windows; update settings tables if new sections or fields were added; remove entries for removed windows. Keep descriptions concise (1–2 sentences per window, tables for settings/fields).

**Preset Library** — update the category table and count if new preset categories or files were added.

**Pipeline Architecture** — update the ASCII diagram if the data flow changed (new stages, new branches, renamed services). Keep it readable — one box per major stage.

**Event Configuration Fields** — add new fields/tabs; remove obsolete ones. Group fields into their tab sections. Use short descriptions.

**C# Scripting** — update globals table if new injected variables were added; update security sandbox rules if the syntax walker changed.

**Solution Structure** — add new projects or top-level folders; add new subdirectories under existing projects when they represent meaningful new capabilities.

**Technology Stack** — add new dependencies; remove dropped ones; update version notes.

**Data Files** — add new files/folders created by the app; update the database tables list.

**Privacy** — update if new external services are called (new AI providers, new STT/TTS services, new telemetry — or the absence of it).

### Step 3 — Style rules
- Match the existing heading hierarchy, table formatting, and list style exactly
- Keep bullet points and table cells concise — one clear sentence is better than a paragraph
- Do not add sections that don't exist yet unless the change clearly warrants a new top-level section
- Do not rewrite sections that are still accurate
- Do not add commentary about what you changed — just make the changes
