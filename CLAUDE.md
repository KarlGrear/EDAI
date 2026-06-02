# Elite Dangerous AI (EDAI)

Windows desktop app: tails Elite Dangerous journal files → routes configured events through OpenAI, Claude, or Gemini → displays responses + reads them via TTS. Token-conscious — only user-configured events trigger AI calls.

**Artifacts next to executable:** `EDAI.db` (SQLite), `EDAI.log` (flat file), `voice_cache/` (Edge TTS mp3s), `session.json` (mutable session state), `Presets/` (bundled preset configs)

---

## Tech Stack
- C# / .NET 10 · WPF MVVM · CommunityToolkit.Mvvm (`[ObservableProperty]`, `[RelayCommand]`)
- MaterialDesignThemes · OpenAI .NET SDK · AvalonEdit · NAudio · Velopack
- Claude integration: raw `HttpClient` against `api.anthropic.com` (no Anthropic SDK)
- TTS: `System.Speech.Synthesis` (SAPI, offline) and Edge Neural Voices (WebSocket, no key needed)
- SQLite via EF Core 10 · Microsoft.Extensions.DependencyInjection
- Windows only; `<UseWindowsForms>true</UseWindowsForms>` for FolderBrowserDialog

## Solution Layout
```
EDAI.Core/    — business logic, models, interfaces, journal, pipeline, TTS, scripting, OpenAI
EDAI.UI/      — WPF: Views, ViewModels, Controls, Converters, Services, Validators
EDAI.Data/    — EF Core: Entities, Repositories (DpapiHelper lives here), Migrations
EDAI.Tests/   — xUnit tests mirroring Core structure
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
`PipelineOrchestrator` uses `Dictionary<int, DateTime> _lastTriggerTimes + lock (_cooldownLock)`, not `ConcurrentDictionary` — the read-check-write sequence isn't atomic without a lock. Cooldown is keyed on `config.Id`. Both `ProcessAsync` and `ProcessWithConfigAsync` must call `IsCooldownActive`.

### Window shutdown
`ShutdownMode = OnExplicitShutdown`; only `BeginShutdown()` exits. In `OnClosing`: cancel the close, `await SaveWindowStateAsync(...)`, then call `BeginShutdown()` — this re-enters `OnClosing` with `IsShuttingDown = true` which lets it through. **Shift+X always exits** regardless of MinimizeToTray.

### Tests
`EDAI.Tests` uses xUnit. Test files mirror the source structure under matching subdirectories (`Journal/`, `Matching/`, `Models/`, `OpenAI/`, `Pipeline/`, `Scripting/`, `TTS/`).

**After every code change — add, update, or remove tests as appropriate.** When a class is deleted, delete its test file. When a new class is added, add a corresponding test file. When behavior changes, update the relevant tests. Never leave tests exercising code that no longer exists.

Test subdirectories: `Data/Repositories/`, `Input/`, `Journal/`, `Matching/`, `Models/`, `OpenAI/`, `Pipeline/`, `Scripting/`, `TTS/`, `UI/Services/`.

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
| `EDAI.Brush.NotificationBackground` | Overlay notification panel background |
| `EDAI.Brush.NotificationTitle` | Overlay notification title text |
| `EDAI.Brush.NotificationBody` | Overlay notification body text |
| `EDAI.Brush.NotificationBorder` | Overlay notification border |
| `EDAI.Brush.NotificationAccentLow` | Priority accent — Low (green) |
| `EDAI.Brush.NotificationAccentMedium` | Priority accent — Medium (blue) |
| `EDAI.Brush.NotificationAccentHigh` | Priority accent — High (orange) |
| `EDAI.Brush.NotificationAccentCritical` | Priority accent — Critical (red) |
| `EDAI.Brush.VoiceOverlayListening` | Voice overlay indicator — listening state |
| `EDAI.Brush.VoiceOverlayProcessing` | Voice overlay indicator — processing state |

**Styles** (apply to controls in forms):

| Key | Applies to |
|---|---|
| `EDAI.Button.Primary` | All action buttons |
| `EDAI.Form.TextBox` | Text inputs in forms |
| `EDAI.Form.PasswordBox` | Password inputs in forms |
| `EDAI.Form.ComboBox` | Dropdowns in forms |
| `EDAI.Form.CheckBox` | Checkboxes in forms |
| `ToolbarComboBoxStyle` | ComboBoxes embedded in toolbar areas |
| `EDAI.Toolbar.Separator` | Vertical separator lines in toolbar areas |

### Rules for New UI
- Use `Style="{StaticResource EDAI.Form.TextBox}"` (and equivalent) on all form controls — not inline properties.
- Use `Background="{DynamicResource EDAI.Brush.ToolbarBackground}"` for panel/section headers.
- Use `Foreground="{DynamicResource EDAI.Brush.ToolbarForeground}"` for text in toolbar/header areas.
- If a new brush is needed, add it to `App.xaml` and wire it into `ApplyAppearance` in `App.xaml.cs`. Ask before adding new brush keys — the existing set covers most cases.
- When adding a new form or control and the correct resource to use is ambiguous, **ask rather than assume**.

---

## Architecture Conventions
- ViewModels have zero WPF type references. Confirmation dialogs: `Func<string, string, bool>? ShowConfirmation` delegate, wired in code-behind to `MessageBox.Show`. Navigation from VMs: `Action? OpenXxxRequested` delegate, same pattern.
- All service contracts in `EDAI.Core/Interfaces/`. All registrations in `App.xaml.cs BuildServiceProvider()`. Key registered services include repositories, pipeline services, TTS, scripting, `INotificationOverlayService`, `IVoiceInputService`, `IGlobalHotkeyService`, `IGlobalScriptRepository`, `IFileDialogService`, `IGeminiService`, and all ViewModels/Windows.
- `JournalPathOptions` mutable singleton: set `.Path` after `settingsRepo.GetAsync()` but **before** `watcher.StartAsync()`.
- `ActionQueue` priority FIFO: all output ops (display, TTS, response log writes) go through it in order. Higher-priority actions (`AnnouncementPriority`: `Low`, `Medium`, `High`, `Critical`) pre-empt lower-priority ones. Priority is set per-config via `EventConfigurationModel.Priority`.
- API keys encrypted with Windows DPAPI (`ProtectedData.CurrentUser`); decrypted in `SettingsRepository.ToModel()`. `OpenAiApiKey`, `ClaudeApiKey`, and `GeminiApiKey` are all DPAPI-encrypted.
- `async/await` throughout — no `.Result` or `.Wait()`. Null safety: `<Nullable>enable</Nullable>` in all projects. One class per file.

### AI Provider Routing
`PipelineOrchestrator.SendAiAsync(prompt, modelOverride)` routes to the appropriate service based on the effective model string (case-insensitive prefix match):
- `"claude-"` → `IClaudeService`
- `"gemini-"` → `IGeminiService`
- anything else → `IOpenAIService`

All three services are registered as singletons; only one is called per pipeline run. Per-config `ModelOverride` takes precedence over the app-default model from settings.

### Voice Input
`IVoiceInputService` (implemented by `VoiceInputService`) listens for a configurable global hotkey via `IGlobalHotkeyService`. On activation it records audio, transcribes via `WhisperSpeechEngine` (OpenAI Whisper API) or `SapiSpeechEngine` (offline SAPI), then:
1. Checks `IVoiceTriggerMatcher.FindVoiceMatchesAsync` against the transcription — if any configs match, each runs through `IPipelineOrchestrator.RunDirectAsync`; the response is stored to `IConversationHistoryRepository`.
2. If no voice-trigger configs match, the transcribed text is sent as a conversational AI call using `SettingsModel.Voice*` settings; history context is prepended from `IConversationHistoryRepository.GetWindowAsync`.

State changes (`Idle → Listening → Transcribing → Thinking → Idle`) are surfaced via `IVoiceInputService.StateChanged` and drive `VoiceOverlayWindow` (a small always-on-top HUD). Push-to-talk mode is controlled by `VoicePttMode` (`Toggle | Hold`). Voice input is started/stopped by `App.xaml.cs` based on `SettingsModel.VoiceInputEnabled`.

### Custom Controls (`EDAI.UI/Controls/`)
New reusable controls live here. Current controls:

**`CodeSnippetPanel`** — right sidebar in Script Designer. Shows categorized, drag-droppable snippet library. Only visible when `IsProcessScript = true`. Fires `EditorExpansionRequested` / `EditorCollapseRequested` events to trigger a full-screen overlay in the host window (no separate window).

**`JsonTextBox`** — reusable text input with built-in Format JSON, and Ctrl+F find/replace bar. Uses adorner-based match highlighting. Used for test trigger JSON input in Script Designer.

**`ScriptEditor`** — AvalonEdit surface with Roslyn background compilation and inline error display. Used in Script Designer.

**`HsvColorPicker`** — HSV-based color picker used in the Theme customization window.

**`HelpIcon`** — small icon control for displaying contextual help text in forms.

**`EdaiTokenHighlighter`** — syntax highlighting definition for the script editor, driven by `SettingsModel` syntax color properties.

**`TokenCompletionProvider`** — code completion/IntelliSense provider for the script editor surface.

### Value Converters (`EDAI.UI/Converters/`)
Register all converters in `App.xaml` `<Application.Resources>` so they are available application-wide.

Current converters:
- `BoolToExpandArrowConverter` — `true → "▾"`, `false → "▸"`
- `InverseBoolConverter` — `true → false`, `false → true`
- `InverseBoolToVisibilityConverter` — `true → Collapsed`, `false → Visible`
- `EnumToBoolConverter` — compares enum value to `ConverterParameter`; returns `bool`. Used for radio-button-style enum binding and `TriggerType` / `VoiceTriggerPatternMode` radio buttons.

---

## Pipeline Architecture

### Flow (per trigger)
`PipelineOrchestrator.RunAsync` executes three stages in sequence for every matched config:

1. **Trigger condition** — if `TriggerConditionScript` is set, evaluate it as a Roslyn script returning `bool`. Skip if it returns false.
2. **Process** — determined by `ProcessingType`:
   - `Ai` — `PromptBuilder.Build(context)` assembles the user message; `SendAiAsync` routes to `IOpenAIService` or `IClaudeService`; raw JSON stored in `context.RawAiResponse`.
   - `Script` — `IScriptingService.RunProcessScriptAsync` executes the process script; `ScriptResult.ToJson()` produces raw JSON; stored in `context.RawAiResponse`.
   - `None` — `context.RawAiResponse` stays null; nothing is dispatched.
3. **Parse + dispatch** — `IResponseParser.Parse` reads `Display` and `Announcement` from the raw JSON into `AiResponse`; `IOutputDispatcher.DispatchAsync` enqueues the action.

### Key pipeline classes

**`PipelineContext`** — mutable state bag threaded through a single pipeline run. Properties: `Config`, `TriggeringEvent`, `BuiltPrompt`, `RawAiResponse`, `ParsedResponse`, `SkipResponseLog` (when true, `OutputDispatcher` skips the response log write — used for script error notifications).

**`ConfigPipeline`** — internal per-config unbounded channel queue. Multiple configs run concurrently; triggers within the same config are serialized. `PipelineOrchestrator` keeps a `ConcurrentDictionary<int, ConfigPipeline>` (one per config).

**`TriggerMatcher`** — loads all enabled configs and returns those whose `TriggerEvent` matches `ParsedJournalEvent.EventType` (case-insensitive string comparison). Configs with `TriggerType = Voice` are excluded — they only fire from voice. Configs with `TriggerType = JournalEvent` or `Both` are included.

**`VoiceTriggerMatcher`** — `IVoiceTriggerMatcher` / `VoiceTriggerMatcher` in `EDAI.Core/Pipeline/`. Loaded by `VoiceInputService`. For each enabled config with `TriggerType = Voice | Both`, tests the transcribed text against `VoiceTriggerPatterns` using either Simple or Regex mode. Simple mode: ordered word matching with `[optional]` words; each pattern line is independent. Regex mode: each pattern line is a .NET regex tested with `RegexOptions.IgnoreCase`; invalid patterns are skipped (no exception). Configs with `TriggerType = JournalEvent` are excluded.

**`PromptBuilder`** — assembles the AI user message: config prompt → triggering event JSON → selected aux files (Status, NavRoute, Market, etc.) → filtered session variables → schema instruction. The schema instruction tells the model to respond with `{"Display": "...", "Announcement": "..."}`.

**`ResponseParser`** — parses any raw JSON (AI or script) into `AiResponse`. Reads `Display` → `DisplayedOutput` and `Announcement` → `AnnouncedOutput`. Ignores unknown fields.

**`OutputDispatcher`** — final stage, runs on the global `ActionQueue` consumer (FIFO priority-ordered):
1. **Display** — raises `ResponseReceived` event when `DisplayedOutput` is non-empty or `DisplayTitle` is set. `App.xaml.cs` handles this event and, when `ShowOverlayNotification` is true, calls `INotificationOverlayService.Show()`.
2. **Announce** — calls `ApplyVoiceOverride` then `ITtsService.SpeakAndWaitAsync` when `AnnouncedOutput` is non-empty. Awaited — next action waits for speech to finish.
3. **Persist** — writes a `ResponseLogModel` to SQLite (includes `SessionHistoryId` from `ISessionHistoryRepository.GetCurrentSessionAsync()`). Also calls `TrimToLimitAsync` to enforce `ResponseLogRetentionLimit`.

No display/announce conditions exist — routing is determined entirely by whether the processor populated those fields.

### Voice override (`ApplyVoiceOverride`)
Applied in `OutputDispatcher` before each announcement, safe because the action queue is single-consumer:
- `TtsVoiceMode.Specific` — call `ITtsService.SetVoice(config.TtsVoiceOverride)` if non-blank.
- `TtsVoiceMode.Random` — pick a random voice from `ITtsService.GetAvailableVoices()`.
- `TtsVoiceMode.SystemDefault` — leave voice unchanged.
- All modes — apply per-config prosody: `rateOffset = TtsRateBase + random(±TtsRateVariability)`, same for pitch.

---

## EventConfigurationModel Schema

Key properties on `EventConfigurationModel`:

| Property | Type | Purpose |
|---|---|---|
| `TriggerType` | `TriggerType` | `JournalEvent \| Voice \| Both` — controls whether config fires from journal, voice commands, or either |
| `VoiceTriggerPatterns` | `string?` | Multi-line patterns (one per line) matched against STT transcript |
| `VoiceTriggerPatternMode` | `VoiceTriggerPatternMode` | `Simple` (ordered word match + `[optional]`) or `Regex` (.NET regex per line) |
| `TriggerEvent` | `string` | Single journal event type name (e.g. `"FSDJump"`); only used when `TriggerType != Voice` |
| `ProcessingType` | `ScriptProcessingType` | `None \| Ai \| Script` |
| `ProcessScript` | `string?` | C# process script source |
| `TriggerConditionScript` | `string?` | C# condition script, evaluated before processing |
| `Prompt` | `string` | User prompt sent to AI (when `ProcessingType = Ai`) |
| `ModelOverride` | `string?` | Per-config OpenAI/Claude model; null = app default |
| `Priority` | `AnnouncementPriority` | `Low \| Medium \| High \| Critical` — action queue priority |
| `TtsVoiceMode` | `TtsVoiceMode` | `SystemDefault \| Random \| Specific` |
| `TtsVoiceOverride` | `string?` | Voice name when `TtsVoiceMode = Specific` |
| `TtsRateBase` | `int` | Base rate offset (%) |
| `TtsRateVariability` | `int` | Max random ± added to base rate |
| `TtsPitchBase` | `int` | Base pitch offset (Hz) |
| `TtsPitchVariability` | `int` | Max random ± added to base pitch |
| `AiIncludeStatus` | `bool` | Append Status.json to AI prompt |
| `AiIncludeNavRoute` | `bool` | Append NavRoute.json to AI prompt |
| `AiIncludeMarket` | `bool` | Append Market.json to AI prompt |
| `AiIncludeOutfitting` | `bool` | Append Outfitting.json to AI prompt |
| `AiIncludeShipyard` | `bool` | Append Shipyard.json to AI prompt |
| `AiIncludeShipLocker` | `bool` | Append ShipLocker.json to AI prompt |
| `AiIncludeModulesInfo` | `bool` | Append ModulesInfo.json to AI prompt |
| `AiSessionKeys` | `List<string>` | Session variable keys injected into AI prompt |
| `TriggerTimeoutMs` | `long` | Cooldown in milliseconds (0 = no cooldown) |
| `DisplayTitle` | `bool` | Always fire display even with empty output |
| `AnnounceTitle` | `bool` | Prepend config title to announced text |
| `ShowOverlayNotification` | `bool` | Show notification overlay popup |
| `PipelineId` | `Guid` | Stable cross-system identity used for preset import matching |
| `LastModified` | `DateTime` | Compared against preset file to detect updates |
| `TestTriggerJson` | `string?` | Saved test trigger JSON for the Script Designer |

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

## Preset System

### Overview
Presets are bundled `*.edai.json` configs shipped with the app. They live in the repo at `presets/` (root level) and are copied to `Presets/` next to the executable at build time via `EDAI.UI.csproj`:
```xml
<Content Include="..\presets\**\*.edai.json">
  <CopyToOutputDirectory>Always</CopyToOutputDirectory>
  <Link>Presets\%(RecursiveDir)%(Filename)%(Extension)</Link>
</Content>
```

### Preset File Extension
All exported/generated config files **must use the `.edai.json` extension** (e.g. `nav-01-jump-arrival-briefing.edai.json`). This is the extension `PresetImportService` scans for at runtime and the build glob copies to the output directory. Never use plain `.json` for preset files.

### Import Behavior
Two import phases run at startup:

**First-run bootstrap** (App.xaml.cs, once only when `PresetsImported = false`): imports all preset files directly without PipelineId tracking; sets `PresetsImported = true` afterward.

**Ongoing scan** (`MainWindow.OnLoaded`, every startup if `PresetAutoImportEnabled = true`): calls `PresetImportService.ScanAsync()` which recursively scans `Presets/` for `*.edai.json` files and compares `PipelineId` (identity) and `LastModified` (version) against existing DB configs:
- **New** (`PipelineId` not in DB) → added to `NewConfigs` list
- **Updated** (`PipelineId` found but `LastModified` is newer) → added to `UpdatedConfigs` list
- **Current** (same or older `LastModified`) → skipped

Behavior for new and updated configs is controlled independently by `SettingsModel.PresetNewConfigBehavior` and `PresetUpdatedConfigBehavior` (`PresetImportBehavior` enum: `Never | Automatic | Prompt`). When `Prompt`, the `PresetImportChoiceDialog` is shown to the user.

### Export Format (backwards compatible)
New fields added alongside existing ones — never replace:
```json
"processingType": "Script",
"processScript": "...",
"triggerConditionScript": null
```
If `processingType` is absent, treat as `Ai` when `sendToAi` is true, else `None`. Existing configs load unchanged.

`ConfigExportDocument` is the top-level wrapper: `{ "edaiExportVersion": "...", "exportedAt": "...", "configuration": { ... } }`. The inner `configuration` object is a `ConfigExportPayload` which mirrors `EventConfigurationModel` minus DB-only fields (`Id`, `CategoryId`, `CreatedAt`, `UpdatedAt`). `CategoryName` and `IsEnabled` **are** included in the export.

---

## Scripting Engine

C# scripting via Roslyn (`Microsoft.CodeAnalysis.CSharp.Scripting`). Two script types only — do not add others without revisiting this design.

### Two Script Types

**Condition script** — used for `TriggerConditionScript`. Returns `bool`. When false, the pipeline skips this trigger entirely.

**Process script** — used when `ProcessingType = Script`. Void; populates `Result` as a side effect. `Result.ToJson()` produces `{"Display": "...", "Announcement": "..."}` (plus any custom fields), parsed by `ResponseParser` identically to an AI response. Only `Display` and `Announcement` are consumed downstream; custom fields are available in the JSON but not displayed or announced.

### Globals (injected into every script)

| Variable | Type | Source |
|---|---|---|
| `Trigger` | `JsonNode` | The journal event that fired |
| `NavRoute` | `JsonNode` | NavRoute.json |
| `Status` | `JsonNode` | Status.json |
| `Market` | `JsonNode` | Market.json |
| `Outfitting` | `JsonNode` | Outfitting.json |
| `Shipyard` | `JsonNode` | Shipyard.json |
| `ShipLocker` | `JsonNode` | ShipLocker.json |
| `ModulesInfo` | `JsonNode` | ModulesInfo.json |
| `Session` | `JsonNode` | session.json — **always read fresh from disk at each access** |
| `AppVars` | `IReadOnlyDictionary<string, string?>` | Snapshot of all AppVar key-value pairs loaded at script start; secrets decrypted |
| `EventHistory` | `JsonArray` | Chronological snapshot of recent journal events (oldest at index 0, newest at end); capped at 500; available in all scripts |
| `Binds` | `IBindsReader` | Elite Dangerous keybindings (all scripts) |
| `Input` | `ScriptInputGlobal` | Keyboard input methods — **process scripts only, requires Allow Game Input** |
| `Journal` | `ScriptJournalGlobal` | Event-await methods — **process scripts only, requires Allow Game Input** |
| `Result` | `ScriptResult` | **Process scripts only** |

Aux file globals are `null` if the file doesn't exist — scripts must null-check.
`Session` is also `null` when session.json doesn't exist yet. Unlike the other aux globals (snapshots taken at script start), `Session` re-reads the file on every property access so concurrent pipeline writes are immediately visible.
`AppVars` is an empty dictionary (never null) if no entries exist.

**Session write methods (available in all scripts):**

| Method | Description |
|---|---|
| `SetSession(string key, JsonNode? value)` | Set a key; pass null to remove it |
| `DeleteSession(string key)` | Remove a key if present |
| `ClearSession()` | Clear all values |

### ScriptResult

```csharp
public sealed class ScriptResult
{
    public string? Announcement { get; set; }
    public string? Display { get; set; }
    public string? this[string key] { get; set; } // arbitrary named fields (serialized but not consumed)
}
```

`ToJson()` produces `{"Display": "...", "Announcement": "..."}`. `ResponseParser` reads only `Display` and `Announcement`; custom indexed fields are present in the JSON but ignored by the parser.

### Global Scripts

User-defined C# static classes stored in the DB (`GlobalScriptModel`, managed via `IGlobalScriptRepository`). A script opts in to a global by adding `using static ClassName;` at the top. `GlobalScriptInjector.Assemble(script, enabledGlobals)` prepends the source of each referenced global class before the script is compiled, in the order the directives appear. The `using static` directives remain so Roslyn resolves member names. Only classes referenced by the current script are injected — unused globals are skipped.

`GlobalScriptInjector.InsertUsingStatic(script, className)` inserts a new `using static` directive alphabetically after any leading comment block. `GlobalScriptInjector.ParseReferencedNames(script)` returns all class names referenced by `using static X;` in a script.

`IScriptingService.UpdateGlobalScripts(globals)` replaces the active set; no cache clear is needed because cache keys include the assembled (globals-injected) source. `IScriptingService.RunGlobalTestAsync(classSource, testExpression)` compiles the global class and evaluates an expression against it — used by the Script Designer global test runner.

### ScriptCommentExtractor

`ScriptCommentExtractor.ExtractLeadingComment(source)` — static utility that returns the plain text of the leading `//` line block or `/* */` block from a script, stripping comment syntax. Used by the UI to show a description preview without running the script.

### Auto-injected Namespaces (always available)
`System` · `System.Collections.Generic` · `System.Linq` · `System.Text` · `System.Text.Json` · `System.Text.Json.Nodes`

### Permission-gated Namespaces (App Settings — all off by default)
| Permission | Namespace |
|---|---|
| File System | `System.IO` |
| Network | `System.Net.Http` |
| Process Execution | `System.Diagnostics` |
| Reflection | `System.Reflection` + must pass syntax walker |

### Syntax Walker — Always Blocked
Run against script source before compilation. Reject on any of:
- Member access: `.Assembly`, `.GetMethod/GetMethods`, `.GetProperty/GetProperties`, `.GetField/GetFields`, `.GetConstructor/GetConstructors`, `.GetMembers/GetMember`, `.GetRuntimeMethod/GetRuntimeProperty/GetRuntimeField/GetRuntimeMember`, `.InvokeMember`, `.CreateInstance`
- `Type.GetType(...)` · `Assembly.Load/LoadFrom/LoadFile/LoadWithPartialName`
- `Activator.CreateInstance/CreateInstanceFrom` · `AppDomain` identifier (any access)
- `dynamic` keyword · `unsafe` blocks · `fixed` statements · `extern` methods · `DllImport` or `LibraryImport` attributes

---

## Script Designer

Separate window (`ScriptDesignerWindow`) with three-column layout:
1. **Left (main editor)** — `ScriptEditor` control (AvalonEdit) with Find/Replace overlay (Ctrl+F), Roslyn background compilation, error display, test execution against real journal data.
2. **Center** — Test Trigger JSON input (`JsonTextBox`), output panel, globals reference expander.
3. **Right sidebar (280 px)** — `CodeSnippetPanel`, visible only when `IsProcessScript = true`.

Window position/size persisted in `SettingsModel` (`ScriptDesignerLeft`, `ScriptDesignerTop`, `ScriptDesignerWidth`, `ScriptDesignerHeight`).

### Code Snippets Library

Persistent, database-backed library of reusable script fragments. Managed via `ICodeSnippetRepository` / `CodeSnippetRepository`. Seeded with ~42 built-in snippets across 8 categories on first run, plus 35 external API snippets across 3 categories (Spansh, EDSM, Inara) added via `SeedApiSnippetsAsync()`, plus 8 Game Input snippets added via `SeedGameInputSnippetsAsync()`. All seedings are idempotent.

**Models:**
- `CodeSnippetModel` — `Id, Name, Code, SortOrder, ItemType (Snippet|Separator), IsExpanded`
- `CodeSnippetItemType` enum — `Snippet = 0`, `Separator = 1`

**ViewModel structure:**
- `CodeSnippetsViewModel` — list management, CRUD, drag-drop reordering, collapse/expand groups, visibility recomputation
- `CodeSnippetItemViewModel` — single item; separators show child count when collapsed (`"Session (8)"`)

**Drag-drop:** Snippets drag by handle icon; dropping on the editor inserts code at caret. Separators move with their entire child group. `InsertionLineAdorner` provides visual drop-point feedback.

**Expanded editor overlay:** Clicking into the small code editor fires `EditorExpansionRequested`; the host window shows a full-screen overlay `Border` (no new window). Two-way sync uses `_expandedEditorSyncing` flag to prevent feedback loops.

**`JsonTextBox` control:** Built-in Format JSON action, Ctrl+F Find/Replace bar (floats top-right), adorner-based match highlighting (current match = bright orange; other matches = light orange). Case-sensitive toggle, previous/next, replace single/all.

---

## Voice Triggers

Configs can fire from voice commands in addition to (or instead of) journal events. Controlled by `TriggerType` on each `EventConfigurationModel`:

| Value | Fires from |
|---|---|
| `JournalEvent` (default) | Journal events only — existing behavior |
| `Voice` | Voice commands only |
| `Both` | Either journal event or voice command |

### Pattern Matching

When `TriggerType` includes voice (`Voice` or `Both`), the config's `VoiceTriggerPatterns` is a multi-line string where each line is an independent pattern.

**Simple mode** (`VoiceTriggerPatternMode.Simple`):
- Pattern words must appear in the transcript in the same left-to-right order (non-contiguous is fine).
- Words wrapped in `[brackets]` are optional — the match succeeds whether they appear or not.
- Matching is case-insensitive.
- Example: `"jump [to] system"` matches "jump to the next system" and "jump system now".

**Regex mode** (`VoiceTriggerPatternMode.Regex`):
- Each line is a .NET regular expression tested with `RegexOptions.IgnoreCase`.
- Invalid patterns are silently skipped (no exception thrown).
- Example: `@"\bjump\b"` matches any transcript containing the word "jump".

### Flow
`VoiceInputService.HandleTranscriptionAsync`:
1. Calls `IVoiceTriggerMatcher.FindVoiceMatchesAsync(transcript)`.
2. For each matching config, calls `IPipelineOrchestrator.RunDirectAsync(config, syntheticEvent)` which returns an `AiResponse?`.
3. Stores `user` + `assistant` turns in `IConversationHistoryRepository` if the response is non-null.
4. If no voice-trigger configs matched, falls back to the conversational voice AI call (uses history window).

---

## Conversational Memory

Rolling conversation history for the voice AI fallback path, stored in the `ConversationHistory` SQLite table.

**Repository:** `IConversationHistoryRepository` / `ConversationHistoryRepository`

**Model:** `ConversationHistoryModel` — `Id`, `Role` (`"user"` | `"assistant"`), `Content`, `Timestamp`

**Key methods:**
- `AddAsync(entry)` — append a turn
- `GetWindowAsync(maxTurns, maxAgeHours)` — returns the most recent `maxTurns` entries that are no older than `maxAgeHours`, ordered chronologically (oldest first)
- `TrimAsync(maxTurns, maxAgeHours)` — prunes entries beyond the window; called after each voice exchange
- `ClearAllAsync()` — wipes the entire history

**Settings:** `SettingsModel.ConversationHistoryMaxTurns` (default 20) and `ConversationHistoryMaxAgeHours` (default 2), editable in Settings → Voice tab.

**UI:** "Forget Conversation Memory" button in the main toolbar (`BrainOff` icon) calls `ClearAllAsync()`.

---

## AppVars

Persistent application-level key-value store for user-configurable values (API keys, preferences, etc.). Stored in the `AppVars` SQLite table.

**Repository:** `IAppVarRepository` / `AppVarRepository`

**Model:** `AppVarModel` — `Id`, `Key`, `Value`, `Description`, `IsSecret` (bool), `IsSystem` (bool)

**Secret handling:** When `IsSecret = true`, the value is encrypted with Windows DPAPI via `DpapiHelper` before being written to `ValueEncrypted`. On read, `DpapiHelper.Decrypt` is applied. The plain `Value` property on the model always holds the decrypted string.

**System entries:** 4 entries seeded at startup by `SeedSystemEntriesAsync()` (idempotent):

| Key | Purpose |
|---|---|
| `SPANSH_API_KEY` | Spansh API authentication |
| `EDSM_API_KEY` | EDSM API authentication |
| `EDSM_COMMANDER_NAME` | EDSM commander name for flight log queries |
| `INARA_API_KEY` | Inara API authentication |

System entries (`IsSystem = true`) cannot be deleted via `DeleteAsync` — the method is a no-op for them.

**Scripts:** AppVars are exposed as `IReadOnlyDictionary<string, string?> AppVars` in `ScriptGlobals`. The dictionary is populated async by `BuildScriptGlobalsAsync` before script execution. Values are pre-decrypted; scripts access them as plain strings.

**UI:** Settings → App Vars tab. DataGrid shows all vars; Value column is editable. Delete button disabled for system entries. Form at bottom adds new (non-system) entries.

---

## External API Script Globals

Three static helper classes in `EDAI.Core/Globals/` provide methods for calling external APIs from scripts. Access them via `using static` directives:

```csharp
using static SpanshGlobal;
using static EdsmGlobal;
using static InaraGlobal;
```

These classes are **not** auto-injected — they must be listed as user-authored global scripts or referenced explicitly. API keys are read from `AppVars` inside each method. All methods are `async Task<JsonNode?>` returning null on error (never throw).

**SpanshGlobal** — route planning and galaxy data:
`AutocompleteSystem`, `NearestPopulated`, `NeutronRoute`, `RoadToRiches`, `ExobiologyRoute`, `FleetCarrierRoute`, `TouristRoute`, `AmmoniaRoute`, `GenericStarsRoute`, `SearchSystems`, `SearchBodies`, `SearchStations`

**EdsmGlobal** — EDSM system and commander data:
`GetSystem`, `GetSphereSystems`, `GetCubeSystems`, `GetBodies`, `GetEstimatedValue`, `GetStations`, `GetFactions`, `GetTraffic`, `GetDeaths`, `GetCommanderPosition`, `GetCommanderCredits`, `GetPositionFromLogs`

**InaraGlobal** — Inara profile and market data:
`getCommanderProfile`, `getCommanderSquadron`, `getCommanderFleetCarrier`, `getCommunityGoals`, `getStationMarket`, `getStationShipyard`, `getStationOutfitting`, `getSystems`

Requires the Network permission to be enabled in App Settings (`System.Net.Http` namespace gate). Code snippets for all 35 methods are seeded into the Code Snippets Library under Spansh/EDSM/Inara categories.

---

## Game Input Automation

Scripts can send keyboard input to Elite Dangerous and react to the resulting journal events. Controlled by the **Allow Game Input** permission (App Settings → Scripting, off by default). Also requires `<UseWindowsForms>true</UseWindowsForms>` already present in `EDAI.UI.csproj`.

### Permission and Timing

**`ScriptingAllowGameInput`** (`bool`, default `false`) — gates access to the `Input.*` and `Journal.*` globals. When false, calling any method on those globals throws `InvalidOperationException`.

**`GameInputWaitMultiplier`** (`GameInputWaitMultiplier` enum, default `Normal`) — scales all `Input.Wait` durations:
- `Slow` = 1.5× — for older machines or games with longer loading times
- `Normal` = 1.0×
- `Fast` = 0.7× — for high-end machines

Both settings are stored in the `Settings` table and editable in Settings → Scripting tab.

### Key Scan Code Layer

**`ScanCodeMap`** (`EDAI.Core/Input/ScanCodeMap.cs`, `internal`) — maps Elite Dangerous key names (e.g. `"Key_Space"`, `"Key_F1"`) to hardware scan codes. `TryGet(keyName, out ushort scan, out bool extended)` returns false for unknown keys. `AllKeyNames` returns the full set. Case-insensitive. Access via `InternalsVisibleTo("EDAI.Tests")`.

**`SendInputHelper`** (`EDAI.Core/Input/SendInputHelper.cs`, `internal`) — P/Invoke wrapper around Win32 `SendInput`. Always uses `KEYEVENTF_SCANCODE`; adds `KEYEVENTF_EXTENDEDKEY` for navigation keys (arrows, Home, End, Insert, Delete, PgUp/PgDn, NumLock, etc.). Returns false when the key name is unknown (no exception). `KeyDownAsync(key)`, `KeyUpAsync(key)`, `KeyPressAsync(key, holdMs)`.

### Binds Parsing

**`IBindsReader`** (`EDAI.Core/Interfaces/IBindsReader.cs`) — `this[string actionName]` returns `KeyBinding?`; `HasKeyboard(string)` returns bool; `IsHold(string)` returns bool.

**`BindsParser`** (`EDAI.Core/Input/BindsParser.cs`) — reads `StartPreset.start` then `{preset}.binds` from the Elite Dangerous bindings directory. Uses `XDocument` to parse keyboard bindings; ignores `{NoDevice}` entries. Implements `IDisposable` — owns a `FileSystemWatcher` that hot-reloads on `.binds` changes. Key lookup is case-insensitive. Registered as `IBindsReader` singleton in `App.xaml.cs`.

**`KeyBinding`** record — `PrimaryKey`, `PrimaryModifier`, `SecondaryKey`, `SecondaryModifier`, `IsHold`.

**`NullBindsReader`** (`EDAI.Core/Input/NullBindsReader.cs`, `internal`) — null object; all lookups return null/false.

### Clipboard Abstraction

**`IClipboardService`** (`EDAI.Core/Interfaces/IClipboardService.cs`) — `GetText()` returns `string?`; `SetTextAsync(string)` returns `Task`.

**`ClipboardService`** (`EDAI.UI/Services/ClipboardService.cs`) — marshals all clipboard calls to the WPF `Dispatcher` (Win32 clipboard requires an STA thread). Uses `System.Windows.Clipboard` explicitly to avoid ambiguity with `System.Windows.Forms.Clipboard`.

**`NullClipboardService`** (`EDAI.Core/Input/NullClipboardService.cs`, `internal`) — null object.

### Journal Event Bus

**`IJournalEventBus`** (`EDAI.Core/Interfaces/IJournalEventBus.cs`) — `Publish(eventType, data)`, `WhenNextAsync(eventType, timeoutMs, ct)`, `WhenNextAnyAsync(eventTypes[], timeoutMs, ct)`.

**`JournalEventBus`** (`EDAI.Core/Pipeline/JournalEventBus.cs`) — one-shot `TaskCompletionSource<JsonNode?>` bus. Keyed `ConcurrentDictionary<string, ConcurrentDictionary<Guid, TCS>>`. Each `WhenNextAsync` registration uses a unique `Guid`; `Publish` removes and fires all matching slots. Timeout uses `CancellationTokenSource.CreateLinkedTokenSource`. The cancellation registration variable **must** be named (e.g. `reg`), not `_`, because `_` conflicts with the discard operator used in `TryRemove(id, out _)`.

`PipelineOrchestrator.ProcessAsync` calls `_journalEventBus.Publish(...)` for every parsed event before routing to config pipelines. The publish call is wrapped in `try/catch` — event bus errors must never propagate into the pipeline.

**`NullJournalEventBus`** (`EDAI.Core/Pipeline/NullJournalEventBus.cs`, `internal`) — null object; `WhenNextAsync` / `WhenNextAnyAsync` return null immediately.

### Script Globals — Input and Journal

Both globals are populated in `PipelineOrchestrator.BuildScriptGlobalsAsync`. Condition scripts receive `ScriptInputGlobal.Disabled` and `ScriptJournalGlobal.Disabled` (game-input-not-allowed stubs) to prevent accidental input from condition evaluations.

**`ScriptInputGlobal`** (`EDAI.Core/Scripting/ScriptInputGlobal.cs`) — exposed as `Input` in process scripts:

| Method | Description |
|---|---|
| `Press(key)` | Tap a key by name (returns `bool`: false if unknown key) |
| `Hold(key, ms)` | Hold a key for `ms` milliseconds |
| `KeyDown(key)` | Send key-down only |
| `KeyUp(key)` | Send key-up only |
| `Wait(ms)` | Delay scaled by `WaitMultiplier` |
| `PressBinding(action)` | Press the primary keyboard binding for an ED action |
| `HoldBinding(action, ms)` | Hold the primary keyboard binding |
| `GetClipboard()` | Read clipboard text — **no permission gate** (available in all scripts) |
| `SetClipboard(text)` | Write to clipboard — requires Allow Game Input + process script |
| `Paste()` | Send Ctrl+V |

`GetClipboard()` is the only method with no guards. All other methods throw `InvalidOperationException` if called from a condition script or when Allow Game Input is false.

**`ScriptJournalGlobal`** (`EDAI.Core/Scripting/ScriptJournalGlobal.cs`) — exposed as `Journal` in process scripts:

| Method | Description |
|---|---|
| `WhenNext(eventType, timeoutMs)` | Returns `Task<JsonNode?>` completing on next matching event or null on timeout |
| `WhenNextAny(eventTypes[], timeoutMs)` | Returns `Task<JsonNode?>` completing on first matching event from the list |

Both methods throw if called from a condition script or without Allow Game Input. **Call these BEFORE** sending the key that triggers the event — register the waiter first, then press.

### Script Globals

`ScriptGlobals` properties for game input:

| Variable | Type | Available in |
|---|---|---|
| `Binds` | `IBindsReader` | All scripts |
| `Input` | `ScriptInputGlobal` | Process scripts (condition scripts get disabled stub) |
| `Journal` | `ScriptJournalGlobal` | Process scripts (condition scripts get disabled stub) |

### Settings

| Field | Type | Default | Purpose |
|---|---|---|---|
| `ScriptingAllowGameInput` | `bool` | `false` | Permission gate for Input.* / Journal.* |
| `GameInputWaitMultiplier` | `GameInputWaitMultiplier` | `Normal` | Wait timing scale |

Stored as `INTEGER` and `TEXT` in the `Settings` table (migration `20260527130000_AddGameInputSettings`).

### Code Snippets

`SeedGameInputSnippetsAsync()` (idempotent, keyed on separator name `"Game Input"`) seeds 8 snippets:
`Press Key`, `Hold Key`, `Key Sequence`, `Press Binding`, `Hold Binding`, `Read Clipboard`, `Set Clipboard + Paste`, `Await Journal Event`.

### Input Presets

10 presets in `presets/input/` (`CategoryName: "Input"`, `triggerType: 1` Voice, `processingType: 2` Script):
`fire-weapons`, `deploy-hardpoints`, `boost`, `supercruise`, `hyperspace-jump`, `landing-gear`, `cargo-scoop`, `silent-running`, `chaff`, `night-vision`.
