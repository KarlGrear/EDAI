# Elite Dangerous AI (EDAI)

Windows desktop app: tails Elite Dangerous journal files → routes configured events through OpenAI → displays responses + reads them via TTS. Token-conscious — only user-configured events trigger AI calls.

**Artifacts next to executable:** `EDAI.db` (SQLite), `EDAI.log` (flat file), `voice_cache/` (Edge TTS mp3s)

---

## Tech Stack
- C# / .NET 10 · WPF MVVM · CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`)
- MaterialDesignThemes · OpenAI .NET SDK · NAudio
- TTS: `System.Speech.Synthesis` (SAPI, offline) and Edge Neural Voices (WebSocket, no key needed)
- SQLite via EF Core 10 · Microsoft.Extensions.DependencyInjection
- Windows only; `<UseWindowsForms>true</UseWindowsForms>` for FolderBrowserDialog

## Solution Layout
```
EDAI.Core/    — business logic, models, interfaces, journal, pipeline, TTS, OpenAI
EDAI.UI/      — WPF: Views, ViewModels, Controls, Converters, Services, Validators
EDAI.Data/    — EF Core: Entities, Repositories (DpapiHelper lives here), Migrations
```

---

## Critical Rules — Read These First

### Migrations
**Never run `dotnet ef add migration`.** Write manually every time:
1. `YYYYMMDDHHMMSS_Name.cs` — `Up()` / `Down()`
2. `YYYYMMDDHHMMSS_Name.Designer.cs` — full model snapshot at this point
3. Update `EdaiDbContextModelSnapshot.cs`

### Database access
All DB access goes through repositories. **One exception:** `TryApplyEarlyAppearance()` in `App.xaml.cs` uses raw SQL targeting only stable, long-lived columns so the splash theme loads before migrations run.

### Deleting an EventConfiguration
`ResponseLog → EventConfiguration` FK is `DeleteBehavior.Restrict`. Always delete the related `ResponseLog` rows first, then the config — in the same `SaveChangesAsync` call.

### Button styles
Use `EDAI.Button.Primary` (defined in `App.xaml`, `BasedOn MaterialDesignRaisedButton`) — never `MaterialDesignRaisedButton` directly. `EDAI.Brush.ButtonBackground` and `EDAI.Brush.ButtonForeground` must **always** be set in `ApplyAppearance`, never removed — they are `DynamicResource` targets.

### Trigger cooldown
`PipelineOrchestrator` uses `Dictionary<int, DateTime> + lock (_cooldownLock)`, not `ConcurrentDictionary` — a read-check-write sequence isn't atomic without a lock. Both `ProcessAsync` and `ProcessWithConfigAsync` must call `IsCooldownActive`.

### Window shutdown
`ShutdownMode = OnExplicitShutdown`; only `BeginShutdown()` exits. In `OnClosing`: cancel the close, `await SaveWindowStateAsync(...)`, then call `BeginShutdown()` — this re-enters `OnClosing` with `IsShuttingDown = true` which lets it through. **Shift+X always exits** regardless of MinimizeToTray.

---

## UI Theme Rules

Every new UI element — form controls, panels, borders, text, separators — **must bind to an `EDAI.Brush.*` or `EDAI.Form.*` resource** using `DynamicResource`, never hardcoded colors or `StaticResource`. This ensures the element responds to the user's theme settings at runtime.

### Defined Theme Resources

**Brushes** (updated by `ApplyAppearance` at runtime):

| Key | Purpose |
|---|---|
| `EDAI.Brush.ButtonBackground` | Primary button fill |
| `EDAI.Brush.ButtonForeground` | Primary button text |
| `EDAI.Brush.ToolbarBackground` | Toolbar / header area background |
| `EDAI.Brush.ToolbarForeground` | Toolbar text and icon color |
| `EDAI.Brush.ControlBackground` | Input control background (may be absent — remove key when not set) |
| `EDAI.Brush.ControlBorder` | Input control border (default `#616161`) |
| `EDAI.Brush.ControlHover` | Input control hover highlight (default `#909090`) |

**Styles** (apply to controls in forms):

| Key | Applies to |
|---|---|
| `EDAI.Button.Primary` | All action buttons |
| `EDAI.Form.TextBox` | Text inputs in forms |
| `EDAI.Form.ComboBox` | Dropdowns in forms |
| `EDAI.Form.CheckBox` | Checkboxes in forms |
| `ToolbarComboBoxStyle` | ComboBoxes embedded in toolbar areas |

### Rules for New UI
- Use `Style="{StaticResource EDAI.Form.TextBox}"` (and equivalent) on all form controls — not inline properties.
- Use `Background="{DynamicResource EDAI.Brush.ToolbarBackground}"` for panel/section headers.
- Use `Foreground="{DynamicResource EDAI.Brush.ToolbarForeground}"` for text in toolbar/header areas.
- If a new brush is needed, add it to `App.xaml` and wire it into `ApplyAppearance` in `App.xaml.cs`. Ask before adding new brush keys — the existing set covers most cases.
- When adding a new form or control and the correct resource to use is ambiguous, **ask rather than assume**.

---

## Architecture Conventions
- ViewModels have zero WPF type references. Confirmation dialogs: `Func<string, string, bool>? ShowConfirmation` delegate, wired in code-behind to `MessageBox.Show`. Navigation from VMs: `Action? OpenXxxRequested` delegate, same pattern.
- All service contracts in `EDAI.Core/Interfaces/`. All registrations in `App.xaml.cs BuildServiceProvider()`.
- `JournalPathOptions` mutable singleton: set `.Path` after `settingsRepo.GetAsync()` but **before** `watcher.StartAsync()`.
- `ActionQueue` FIFO serializer: all output ops (display, TTS, response log writes) go through it in order.
- API key encrypted with Windows DPAPI (`ProtectedData.CurrentUser`); decrypted in `SettingsRepository.ToModel()`.
- `async/await` throughout — no `.Result` or `.Wait()`. Null safety: `<Nullable>enable</Nullable>` in all projects. One class per file.

### Custom Controls (`EDAI.UI/Controls/`)
New reusable controls live here. Current controls:

**`CodeSnippetPanel`** — right sidebar in Script Designer. Shows categorized, drag-droppable snippet library. Only visible when `IsProcessScript = true`. Fires `EditorExpansionRequested` / `EditorCollapseRequested` events to trigger a full-screen overlay in the host window (no separate window).

**`JsonTextBox`** — reusable text input with built-in Format JSON, and Ctrl+F find/replace bar. Uses adorner-based match highlighting. Used for test trigger JSON input in Script Designer.

### Value Converters (`EDAI.UI/Converters/`)
Register all converters in `App.xaml` `<Application.Resources>` so they are available application-wide.

Current converters: `BoolToExpandArrowConverter` (`true → "▾"`, `false → "▸"`), `InverseBoolToVisibilityConverter`, plus any previously existing converters.

---

## Edge TTS — Non-Obvious Auth
The auth tokens must go in **URL query parameters**, not HTTP headers — WinHTTP strips custom headers. Uses `SocketsHttpHandler` via `HttpMessageInvoker` to preserve them.
- `Sec-MS-GEC` = SHA-256(rounded FileTime + TrustedClientToken)
- `ConnectionId` = lowercase no-dash GUID (`Guid.NewGuid().ToString("N")`)
- `Cookie: muid=<uppercase-guid>` header required
- SSML prosody: rate as `+N%` offset from 100%; pitch as `+NHz` offset
- Voice cache key: SHA-256 of `phrase+voiceName+language+rate+pitch`; files sharded into 2-char subdirs under `voice_cache/`

---

## Out of Scope
Course plotting, exobiology tracking, fleet carrier management, trade route optimization, multi-commander, cloud sync, any web/API server.

---

## Scripting Engine

C# scripting via Roslyn (`Microsoft.CodeAnalysis.CSharp.Scripting`). Two script types only — do not add others without revisiting this design.

### Two Script Types

**Condition script** — replaces any condition field (`TriggerCondition`, `DisplayCondition`, `AnnounceCondition`). Returns `bool`. Each condition field independently accepts either a template expression (existing) or a script — both coexist, neither replaces the other.

**Process script** — replaces the AI call. `SendToAi: true/false` becomes `ProcessingType` enum: `None | Ai | Script`. Process script is `void` and populates `Result` as a side effect. `Result` is serialized to flat JSON and fed to the template engine identically to an AI response — `|result.X|` tokens work unchanged.

### Globals (injected into every script)

| Variable | Type | Source |
|---|---|---|
| `Trigger` | `JsonNode` | The journal event that fired |
| `Secondary` | `JsonArray` | Collected secondary events |
| `NavRoute` | `JsonNode` | NavRoute.json |
| `Status` | `JsonNode` | Status.json |
| `Market` | `JsonNode` | Market.json |
| `Outfitting` | `JsonNode` | Outfitting.json |
| `Shipyard` | `JsonNode` | Shipyard.json |
| `ShipLocker` | `JsonNode` | ShipLocker.json |
| `ModulesInfo` | `JsonNode` | ModulesInfo.json |
| `Session` | `JsonNode` | session.json — **always read fresh from disk at each access** |
| `Result` | `ScriptResult` | **Process scripts only** |

Aux file globals are `null` if the file doesn't exist — scripts must null-check.
`Session` is also `null` when session.json doesn't exist yet. Unlike the other aux globals (snapshots taken at script start), `Session` re-reads the file on every property access so concurrent pipeline writes are immediately visible.

**Session write methods (available in all scripts):**

| Method | Description |
|---|---|
| `SetSession(string key, JsonNode? value)` | Set a key; pass null to remove it |
| `DeleteSession(string key)` | Remove a key if present |
| `ClearSession()` | Clear all values |

Templates access session via `|session.key|` tokens, identical to `|status.FireGroup|` etc.

### ScriptResult

```csharp
public sealed class ScriptResult
{
    public string? Announcement { get; set; }
    public string? Display { get; set; }
    public string? this[string key] { get; set; } // arbitrary named fields
}
```

Serializes to flat JSON so `|result.Announcement|`, `|result.Display|`, and `|result.anyCustomField|` all resolve via the existing template engine without changes.

### Auto-injected Namespaces (always available)
`System` · `System.Collections.Generic` · `System.Linq` · `System.Text` · `System.Text.Json` · `System.Text.Json.Nodes`

### Permission-gated Namespaces (App Settings — all off by default)
| Permission | Namespace |
|---|---|
| File System | `System.IO` |
| Network | `System.Net.Http` |
| Process Execution | `System.Diagnostics.Process` |
| Reflection | `System.Reflection` + must pass syntax walker |

### Syntax Walker — Always Blocked
Run against script source before compilation. Reject on any of:
- `.Assembly` member access
- `typeof(X).GetMethod/GetProperty/GetField/GetConstructor/GetMembers/InvokeMember`
- `Type.GetType(...)` · `Assembly.Load/LoadFrom/LoadFile`
- `Activator.CreateInstance` · `AppDomain.CurrentDomain`
- `dynamic` keyword · `unsafe` blocks · `extern` / `DllImport`

### Export Format (backwards compatible)
New fields added alongside existing ones — never replace:
```json
"processingType": "Script",
"processScript": "...",
"triggerConditionScript": null,
"displayConditionScript": null,
"announceConditionScript": null
```
If `processingType` is absent, treat as `Ai` when `sendToAi` is true, else `None`. Existing configs load unchanged.

---

## Script Designer

Separate window (`ScriptDesignerWindow`) with three-column layout:
1. **Left (main editor)** — AvalonEdit script surface with Find/Replace overlay (Ctrl+F), Roslyn background compilation, error display, test execution against real journal data.
2. **Center** — Test Trigger JSON input (`JsonTextBox`), output panel, globals reference expander.
3. **Right sidebar (280 px)** — `CodeSnippetPanel`, visible only when `IsProcessScript = true`.

### Code Snippets Library

Persistent, database-backed library of reusable script fragments. Managed via `ICodeSnippetRepository` / `CodeSnippetRepository`. Seeded with ~42 built-in snippets across 8 categories on first run.

**Models:**
- `CodeSnippetModel` — `Id, Name, Code, SortOrder, ItemType (Snippet|Separator), IsExpanded`
- `CodeSnippetItemType` enum — `Snippet = 0`, `Separator = 1`

**ViewModel structure:**
- `CodeSnippetsViewModel` — list management, CRUD, drag-drop reordering, collapse/expand groups, visibility recomputation
- `CodeSnippetItemViewModel` — single item; separators show child count when collapsed (`"Session (8)"`)

**Drag-drop:** Snippets drag by handle icon; dropping on the editor inserts code at caret. Separators move with their entire child group. `InsertionLineAdorner` provides visual drop-point feedback.

**Expanded editor overlay:** Clicking into the small code editor fires `EditorExpansionRequested`; the host window shows a full-screen overlay `Border` (no new window). Two-way sync uses `_expandedEditorSyncing` flag to prevent feedback loops.

**`JsonTextBox` control:** Built-in Format JSON action, Ctrl+F Find/Replace bar (floats top-right), adorner-based match highlighting (current match = bright orange; other matches = light orange). Case-sensitive toggle, previous/next, replace single/all.
