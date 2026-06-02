# Elite Dangerous AI (EDAI)

A Windows desktop AI co-pilot for Elite Dangerous commanders. EDAI watches your journal files in real time, routes configured events through OpenAI or Anthropic Claude, reads responses aloud via Text-to-Speech, and displays them in a compact overlay window. A push-to-talk voice interface lets you ask questions mid-flight and hear spoken answers in seconds.

---

## Features

- **Real-time journal monitoring** — tails the active journal file using `FileSystemWatcher`; no polling, no replaying old events
- **Token-conscious by design** — only events you explicitly configure ever reach the AI; all other events are silently discarded
- **OpenAI and Claude support** — configure a global AI provider (OpenAI or Anthropic Claude); per-event model overrides let you mix providers and model tiers
- **Per-event AI pipelines** — each configuration has its own prompt, TTS rules, trigger condition, and optional Roslyn script
- **C# scripting engine** — write Roslyn scripts as trigger conditions (returning `bool`) or as AI-replacement processors (populating `Result.Display` / `Result.Announcement`); scripts receive the journal event, all seven aux files, and a shared session store as globals
- **Global script library** — define reusable C# static classes in a shared library; any pipeline script can opt in via `using static ClassName;`
- **Priority-ordered action queue** — display, TTS, and response log writes run through a global FIFO queue; `Critical → High → Medium → Low` priority configs pre-empt lower-priority ones
- **Per-config TTS voices** — each pipeline can use a specific voice, a random voice, or the system default; configurable rate and pitch offset with optional variability
- **Edge Neural TTS** — Microsoft Edge neural voices streamed over WebSocket, free to use, no API key needed; results cached to disk keyed on phrase + voice + prosody settings
- **Push-to-talk voice input** — hold or toggle a global hotkey to ask ARIA (a configurable AI companion) anything mid-flight; transcribed via OpenAI Whisper or offline SAPI; spoken answer played back immediately
- **Voice trigger configs** — configure pipelines to fire from spoken commands instead of (or in addition to) journal events; patterns use simple ordered-word matching or .NET regex; rolling conversation history gives ARIA context across exchanges
- **Notification overlay** — floating always-on-top panel that appears on any monitor when a pipeline fires; stacks up to N notifications with configurable display duration, opacity, and per-priority accent colours
- **Preset library** — ~65 bundled preset configs across 14 categories (combat, navigation, scanning, station, surface, security, mining, progression, signals, session, feeders, AI, test, input); auto-imported on first run and updated silently or with a prompt on subsequent runs; 7 bundled global script helper libraries also auto-imported
- **Session store** — persistent key-value store (`session.json`) readable and writable from scripts; feeder presets use it to snapshot loadout, rank, and materials at login
- **Application variables (AppVars)** — persistent key-value store for user-configurable values and API credentials; system entries for Spansh, EDSM, and Inara; secrets encrypted with DPAPI; exposed to scripts as the `AppVars` global
- **External API script globals** — built-in static helpers for Spansh, EDSM, and Inara accessible via `using static SpanshGlobal;` / `EdsmGlobal` / `InaraGlobal`; all methods return null on error; requires Network permission
- **Game input automation** — process scripts can send scan-code keyboard input to Elite Dangerous via `Input.Press`, `Input.Hold`, `Input.PressBinding`; react to resulting journal events via `Journal.WhenNext`; keybindings parsed live from your `.binds` file; requires Allow Game Input permission
- **Security sandbox** — syntax walker blocks unsafe APIs; opt-in permission gates for file system, network, process execution, reflection, and game input access configurable in Settings
- **Local-only configs** — set processing type to `None` to use trigger conditions and TTS for purely local announcements without any AI or script call
- **Per-config model override** — use any OpenAI or Claude model for a specific pipeline; leave blank to use the global default
- **Auxiliary file access** — inject Status.json, NavRoute.json, Market.json, Outfitting.json, Shipyard.json, ShipLocker.json, and ModulesInfo.json directly into AI prompts or scripts at runtime
- **Trigger cooldown** — per-config cooldown (ms) prevents the same pipeline firing too frequently
- **Minimize to system tray** — journal watching and AI pipeline continue running when the window is minimised; right-click the tray icon to restore or exit
- **Full theme customization** — HSV color picker for accent, toolbar, notification overlay, and voice overlay colors; Light/Dark base theme; font family and size; per-element DynamicResource binding so changes apply in real time
- **Encrypted API key storage** — OpenAI and Claude API keys stored using Windows DPAPI, never in plain text
- **SQLite persistence** — all settings, configurations, categories, session history, and response logs stored locally
- **Script Designer** — dedicated editor with AvalonEdit syntax highlighting, Roslyn background compilation, inline error display, drag-droppable code snippets library, and a test runner that sends real journal events through the full pipeline

---

## AI Providers & Costs

EDAI makes one AI call per configured event that fires — events you haven't configured are discarded before they reach any AI service.

### OpenAI
- **API key required** — obtain from [platform.openai.com](https://platform.openai.com)
- Billed per token (input + output) at rates that vary by model; check [openai.com/pricing](https://openai.com/pricing)
- Recommended models: `gpt-4o-mini` (fast, cheap) or `gpt-4o` (more nuanced responses)
- Typical latency per response: **1–4 seconds** depending on model and response length
- Whisper transcription (voice input): billed per minute of audio; see OpenAI pricing page

### Anthropic Claude
- **API key required** — obtain from [console.anthropic.com](https://console.anthropic.com)
- Billed per token (input + output); check [anthropic.com/pricing](https://anthropic.com/pricing)
- Recommended models: `claude-haiku-4-5` (fast, low cost) or `claude-sonnet-4-6` (higher quality)
- Typical latency per response: **1–5 seconds**
- Model routing: EDAI routes to Claude when the effective model name starts with `claude-` (case-insensitive); all other models go to OpenAI

### TTS (no cost)
- **Edge Neural Voices** — free Microsoft neural voices via WebSocket; no API key; results cached to `voice_cache/`
- **SAPI (offline)** — built-in Windows voices; completely local, zero latency overhead

> **Tip:** Use `ProcessingType = None` for docking/undocking announcements and similar events that don't need AI. Use a cheap model (gpt-4o-mini, claude-haiku) with short prompts for high-frequency events like FSD jumps. Reserve expensive models for rare, high-value events.

---

## Prerequisites

| Requirement | Version |
|---|---|
| Windows | 10 or 11 |
| .NET Runtime | 10.0 (LTS) |
| Elite Dangerous | Any (live journal files required) |
| AI API key | OpenAI ([platform.openai.com](https://platform.openai.com)) and/or Anthropic Claude ([console.anthropic.com](https://console.anthropic.com)) |

---

## Building from Source

```powershell
# Clone
git clone https://github.com/kpgrear/EliteDangerousAI.git
cd EliteDangerousAI

# Restore and build
dotnet build

# Run
dotnet run --project EDAI.UI
```

The first run automatically creates `EDAI.db` and `EDAI.log` next to the executable, applies all EF Core migrations, and bootstraps the preset library.

---

## First-Run Setup

1. Launch the application — a splash screen appears while the database initialises. A terms acceptance dialog appears once on first launch.
2. Click the **Settings** (cog ⚙) icon in the toolbar.
3. Under **OpenAI**, paste your OpenAI API key and choose a default model (`gpt-4o-mini` is a good starting point).
4. Optionally, under **Claude**, paste your Anthropic API key and choose a default Claude model.
5. Under **TTS**, select a voice and test it. Switch between SAPI (offline) and Edge Neural voices.
6. Click **Save**.
7. The preset library is imported automatically on the first run. Open **Event Configurations** to see the bundled presets and enable the ones you want.
8. To customise colours, click the **Palette** (🎨) icon.

---

## Application Windows

### Main Window

Always visible while EDAI is running (or in the system tray).

| Area | Description |
|---|---|
| **AI Responses** panel | Scrolling list of responses from all active pipelines, newest first |
| **Event Log** panel | Timestamped list of every journal event type received |
| **Status bar** | Last event received; error messages on the right |
| **Toolbar** | Navigation, quick toggles, and utility buttons |

Toolbar buttons (left to right):

| Icon | Action |
|---|---|
| ⚙ Cog | Application Settings |
| ☰ List | Event Configurations |
| 🧪 Test Tube | Test Screen |
| 📌 Pin | Toggle Always on Top |
| 🔊 Speaker | Toggle TTS on/off |
| 🎨 Palette | Theme Customisation |
| 🗑 Sweep | Clear response panel |
| ℹ Info | About |

### Settings Window

| Section | Options |
|---|---|
| **OpenAI** | API key (DPAPI-encrypted), default model (gpt-4o, gpt-4o-mini, gpt-4-turbo, gpt-4, gpt-3.5-turbo, or any custom ID) |
| **Claude** | API key (DPAPI-encrypted), default Claude model (e.g. claude-sonnet-4-6, claude-haiku-4-5, or any custom ID) |
| **Text-to-Speech** | TTS engine (SAPI / Edge Neural), voice selection with test button, global TTS on/off |
| **Voice Input** | Enable push-to-talk, hotkey (modifier + key), STT engine (Whisper / SAPI offline), PTT mode (Toggle / Hold), microphone device, max recording length, audio cues on/off, context prompt, model override, aux files to include, session keys to inject, conversation history max turns and age |
| **Notifications** | Global tray notification override; notification overlay enable/disable, opacity, display duration, fade duration, max stack size, width, screen, position |
| **Presets** | Auto-import enable/disable; behavior for new presets (Never / Automatic / Prompt); behavior for updated presets |
| **Interface** | Always on Top, Show Splash Screen, journal path override |
| **Font** | Font family (all system fonts), font size slider (8–32 pt) |
| **Security** | Per-permission opt-in gates for scripts: File System, Network, Process Execution, Reflection (all off by default) |
| **Scripting** | Allow Game Input (enables `Input.*` and `Journal.*` globals); game input wait multiplier (Slow / Normal / Fast) |
| **App Vars** | Persistent key-value store for scripts; add, edit, and delete custom entries; system entries for Spansh, EDSM (API key + commander name), and Inara API keys; secret values DPAPI-encrypted |

### Theme Window

Opened via the Palette icon. Changes apply in real time so you can preview before saving. Select an element from the dropdown, adjust the colour using the HSV picker, hex input, or RGB sliders, then click **Save**.

The theme window also exposes **Script Editor syntax colours** — token colours, error underlines, and background can all be customised.

### Notification Overlay

A floating, always-on-top notification panel that appears when a pipeline fires with **Show Overlay Notification** enabled. Notifications stack (up to a configurable limit), animate in/out, and are colour-coded by priority (Low/Medium/High/Critical). The overlay position and size are set by dragging; opacity, duration, and accent colours are configured in Settings → Notifications.

### Voice Input (ARIA)

Push-to-talk AI companion. Configure a global hotkey in Settings → Voice Input, then:

1. **Press the hotkey** (Toggle mode: press to start, press again to stop; Hold mode: hold to record)
2. ARIA records audio from the configured microphone (up to the max recording length)
3. Audio is transcribed — either via **OpenAI Whisper** (API call, billed per minute) or **SAPI** (offline, free)
4. If the transcription matches a **voice trigger config**, that pipeline fires and its response is displayed and spoken
5. If no voice trigger matches, the transcribed question is sent to the AI with a configurable context prompt, conversation history, and any aux files you have enabled
6. The response (`Display` + `Announcement`) is routed through the normal output pipeline — displayed in the main panel and spoken via TTS

A small **Voice Overlay** HUD (configurable opacity, scale, position) shows the current state: `Listening → Transcribing → Thinking → Idle`.

Voice input uses the same model routing as pipeline configs: if `VoiceModelOverride` starts with `claude-` it goes to Claude; otherwise OpenAI.

**Conversation memory** — the AI fallback path maintains a rolling history window (configurable max turns and age). A **Forget Conversation Memory** button in the main toolbar clears it. Voice trigger pipeline responses are also stored to history.

### Event Configurations Window

A filterable list of all event configurations with an inline **Enabled** toggle per row.

- **Category filter** — select a category or "(All)"
- **Search** — matches title or triggering event (partial, case-insensitive)
- **Enabled toggle** — reveals inline Save ✔ / Cancel ✖ buttons
- **Toolbar actions** — New, Edit, Duplicate, Test (opens Test screen pre-loaded), Delete
- **Double-click** any row to edit

### Event Configuration Edit Window

A tabbed form for a single pipeline configuration.

| Tab | Contents |
|---|---|
| **General** | Title, Description, Category, Enabled, Model Override, Priority, Trigger Cooldown (ms), Show Overlay Notification |
| **Trigger** | Trigger Type (Journal Event / Voice / Both), Triggering Event (journal event type), Voice Trigger Patterns (multi-line), Voice Pattern Mode (Simple / Regex), Processing Type (AI / Script / None), Trigger Condition Script (Roslyn `bool`) |
| **Processing** | AI: Prompt text, aux files to include, session keys to inject. Script: C# process script editor. None: informational banner |
| **Action** | TTS Voice Mode (System Default / Random / Specific), Voice Override, Rate Base, Rate Variability, Pitch Base, Pitch Variability, Display Title, Announce Title |

Scripts for both **Trigger Condition** and **Process Script** can be opened in the full **Script Designer** from the relevant field button.

### Script Designer Window

A dedicated three-column editor for writing and validating C# scripts:

- **Left column** — `ScriptEditor` (AvalonEdit) with Find/Replace (Ctrl+F), Roslyn background compilation, inline error display, full-screen expanded editor overlay
- **Centre column** — Test Trigger JSON input (`JsonTextBox` with Format JSON + Find/Replace), output panel, globals reference expander
- **Right sidebar** — `CodeSnippetPanel` (visible for process scripts only): categorised, drag-droppable snippet library; drop snippets directly onto the editor

The **Globals Reference** panel lists every variable injected at runtime (`Trigger`, `Status`, `NavRoute`, `Session`, `Result`, etc.) and the **Session write methods** (`SetSession`, `DeleteSession`, `ClearSession`).

**Global Scripts** — a separate section manages the shared C# class library. Each class is compiled independently; the **Test Runner** lets you write an expression against a global class and see the result without running a pipeline.

### Test Window

**Pipeline Test** — paste one or more raw journal JSON lines, optionally pick a specific configuration, and click **Run Test**. The event routes through the full pipeline (trigger condition, AI call / script, response parsing) exactly as if it came from the journal directory.

**Template Tester** tab has been replaced by the integrated test runner in the Script Designer.

### Category Management Window

Add, rename, and delete categories. Deleting a category still referenced by configurations shows a warning before proceeding.

---

## Preset Library

EDAI ships with ~65 preset configurations across 14 categories, covering the most common in-game events. Presets are bundled with the app in the `Presets/` folder next to the executable and are managed via `PipelineId`-based identity matching.

| Category | Examples |
|---|---|
| **navigation** | Jump arrival briefing, low-fuel warning, unscoopable star, neutron boost, fuel scooped |
| **combat** | Shield status, hull damage, interdiction, cockpit breach, bounty earned, fighter destroyed |
| **scanning** | Valuable body, biological signals, Thargoid surface site, all bodies found, Earth-like world |
| **station** | Docking, undocking, mission accepted/completed/failed |
| **surface** | Planetary approach, touchdown, liftoff, SRV deployed/destroyed |
| **security** | Being scanned, crime against you, wanted status |
| **mining** | Prospector limpet, cargo full |
| **progression** | Rank promotion, approaching next rank, engineering craft |
| **signals** | USS drop, FSS signal |
| **session** | Kill counter, earnings milestone, exploration value |
| **feeders** | Loadout snapshot, session baseline, rank snapshot, materials, cargo, location, jump target |
| **ai** | Death commentary, captain's log, combat debrief |
| **input** | Fire weapons, deploy hardpoints, boost, FSD engage, galaxy map, system map, silent running, night vision, heat sink, shield cell — all voice-triggered |

**Global script presets** — 7 bundled helper libraries (`format-helpers`, `rank-helpers`, `scan-helpers`, `star-helpers`, `station-helpers`, `surface-helpers`, `text-helpers`) are auto-imported alongside pipeline presets and available via `using static` in any script.

**Import behaviour** is controlled per-category in Settings → Presets:
- **Automatic** — silently add new / apply updates on each startup
- **Prompt** — show a dialog listing what changed; you decide what to import
- **Never** — ignore preset files entirely

---

## Pipeline Architecture

```
Journal file (live)
       │  FileSystemWatcher
       ▼
  JournalWatcher          – tails the active journal log, emits complete lines
       │
       ▼
  JournalParser           – extracts "event" field from each JSON line
       │  ParsedJournalEvent
       ├──▶  JournalEventBus.Publish  – notifies Journal.WhenNext waiters in process scripts
       ▼
  TriggerMatcher          – finds enabled configs whose TriggerEvent matches (case-insensitive)
       │                    excludes TriggerType=Voice configs
       │  per-config match list
       ▼
  ConfigPipeline          – per-config Channel queue; triggers within a config are serialized
       │                    multiple configs run concurrently
       ▼
  [Cooldown check]        – if TriggerTimeoutMs > 0 and fired too recently, skip
       │
       ▼
  TriggerCondition        – optional Roslyn script returning bool; skip if false
       │
       ▼
  PromptBuilder           – assembles AI user message: prompt + trigger event JSON +
       │                    selected aux files + filtered session variables + schema instruction
       │
       ▼
  ProcessingDispatcher    – routes by ProcessingType:
       ├──[Ai]────▶  IOpenAIService / IClaudeService  – chat completion, JSON mode
       ├──[Script]─▶ IScriptingService                – Roslyn C# execution; Result → JSON
       └──[None]───▶ (skipped; RawAiResponse stays null)
       │  {"Display": "...", "Announcement": "..."}
       ▼
  ResponseParser          – reads Display and Announcement from raw JSON
       │  AiResponse
       ▼
  OutputDispatcher        – runs on global ActionQueue (priority-ordered FIFO):
       ├──▶  UI response panel      (ResponseReceived event → MainWindowViewModel)
       ├──▶  NotificationOverlay    (INotificationOverlayService.Show, if enabled)
       ├──▶  TtsService             (SpeakAndWaitAsync — next action waits for speech)
       └──▶  ResponseLog            (SQLite — every response persisted)

Voice Input (parallel, independent)
       │  Global hotkey (IGlobalHotkeyService)
       ▼
  VoiceInputService       – records audio → transcribes (Whisper/SAPI)
       │
       ▼
  VoiceTriggerMatcher     – tests transcript against enabled Voice/Both configs
       ├──[match]──▶  PipelineOrchestrator.RunDirectAsync  – full pipeline per matched config
       │               → ConversationHistoryRepository (user+assistant turns stored)
       └──[no match]─▶  Conversational AI call with history window
       │                 routes same as pipeline: OpenAI or Claude by model prefix
       ▼
  OutputDispatcher        – same display/TTS/log path as pipeline responses
```

Events that do not match any enabled configuration are discarded after the parser step — they never reach any AI service and incur no cost.

---

## Event Configuration Fields

### Identity

| Field | Description |
|---|---|
| **Title** | Short name shown in the response panel header |
| **Description** | Optional notes for your own reference |
| **Category** | Optional grouping for the selection list filter |
| **Enabled** | Master on/off switch for this pipeline |

### Triggering

| Field | Description |
|---|---|
| **Trigger Type** | `Journal Event` — fires from matching journal events only. `Voice` — fires from voice commands only. `Both` — fires from either. |
| **Triggering Event** | Single journal event type name (e.g. `FSDJump`, `Docked`). Only used when Trigger Type is not `Voice`. |
| **Voice Trigger Patterns** | Multi-line patterns (one per line) matched against the STT transcript. Only used when Trigger Type includes `Voice`. |
| **Voice Pattern Mode** | `Simple` — ordered word matching with `[optional]` words. `Regex` — one .NET regex per line, invalid patterns skipped. |
| **Trigger Condition Script** | Optional Roslyn C# script that returns `bool`. Receives all globals. Pipeline skips entirely when this returns false. |
| **Trigger Cooldown (ms)** | Minimum time between consecutive triggers for this config. 0 = no cooldown. |

### Processing

| Field | Description |
|---|---|
| **Processing Type** | `AI` — routes to OpenAI/Claude. `Script` — runs a C# Roslyn script; the script populates `Result.Display` and `Result.Announcement`. `None` — skip AI and script entirely. |
| **Prompt** | Instruction sent to the AI. Available when Processing Type is `AI`. |
| **Aux Files** | Checkboxes to include Status, NavRoute, Market, Outfitting, Shipyard, ShipLocker, or ModulesInfo JSON in the AI prompt. |
| **Session Keys** | Specific session variable keys to include in the AI prompt. |
| **Process Script** | C# script run instead of the AI call. Must populate `Result`. Available when Processing Type is `Script`. |
| **Model Override** | Use a specific OpenAI or Claude model for this pipeline only. Leave blank for the global default. Models starting with `claude-` route to Claude; all others to OpenAI. |

### Action

| Field | Description |
|---|---|
| **Priority** | `Low \| Medium \| High \| Critical` — determines position in the action queue when multiple responses are waiting |
| **Display Title** | Always fire display even when Display text is empty (shows the config title) |
| **Announce Title** | Prepend the config title to the spoken text |
| **Show Overlay Notification** | Show a notification in the floating overlay panel when this config fires |
| **TTS Voice Mode** | `System Default` — use the globally configured voice. `Random` — pick a random available voice each time. `Specific` — always use the named voice. |
| **TTS Voice Override** | Voice name when TTS Voice Mode is Specific |
| **Rate Base / Variability** | Speech rate offset (%) and max random ± applied per announcement |
| **Pitch Base / Variability** | Pitch offset (Hz) and max random ± applied per announcement |

---

## C# Scripting

Scripts are compiled and executed by Roslyn (`Microsoft.CodeAnalysis.CSharp.Scripting`). Two types only:

### Condition Scripts

Used in **Trigger Condition Script**. Must return `bool`. When false the pipeline is skipped entirely.

```csharp
// Skip if jumping to Sol
return Trigger?["StarSystem"]?.GetValue<string>() != "Sol";
```

### Process Scripts

Used when **Processing Type = Script**. Void; populate `Result` as a side effect.

```csharp
var bodyCount = Trigger?["Count"]?.GetValue<int>() ?? 0;
var systemName = Trigger?["StarSystem"]?.GetValue<string>() ?? "Unknown";
Result.Announcement = $"Scan complete. {bodyCount} bodies found in {systemName}.";
Result.Display = $"{systemName} — {bodyCount} bodies";
```

### Globals Available in All Scripts

| Variable | Type | Description |
|---|---|---|
| `Trigger` | `JsonNode` | The journal event that fired |
| `Status` | `JsonNode?` | Status.json — null if unavailable |
| `NavRoute` | `JsonNode?` | NavRoute.json |
| `Market` | `JsonNode?` | Market.json |
| `Outfitting` | `JsonNode?` | Outfitting.json |
| `Shipyard` | `JsonNode?` | Shipyard.json |
| `ShipLocker` | `JsonNode?` | ShipLocker.json |
| `ModulesInfo` | `JsonNode?` | ModulesInfo.json |
| `Session` | `JsonNode?` | session.json — re-read on every access |
| `AppVars` | `IReadOnlyDictionary<string, string?>` | Snapshot of all AppVar key-value pairs; secrets decrypted |
| `Binds` | `IBindsReader` | Elite Dangerous keybindings parsed from your `.binds` file |
| `Input` | `ScriptInputGlobal` | **Process scripts only** — keyboard input; requires Allow Game Input |
| `Journal` | `ScriptJournalGlobal` | **Process scripts only** — event-await methods; requires Allow Game Input |
| `Result` | `ScriptResult` | **Process scripts only** — populate Display and Announcement |

### Session Write Methods (all scripts)

```csharp
SetSession("kill_count", JsonValue.Create(42));
DeleteSession("kill_count");
ClearSession();
```

### Global Script Library

Define shared C# static classes in Settings → Scripts. Any pipeline script can opt in:

```csharp
using static MissionTracker;
using static ShipUtils;

var missionCount = GetActiveMissionCount(Session);
Result.Announcement = $"You have {missionCount} active missions.";
```

`GlobalScriptInjector` prepends the source of each referenced class before compilation. Only classes actually referenced are injected.

### Auto-Injected Namespaces

`System` · `System.Collections.Generic` · `System.Linq` · `System.Text` · `System.Text.Json` · `System.Text.Json.Nodes`

### Game Input (Process Scripts)

Requires **Allow Game Input** in Settings → Scripting. `Input` methods send Win32 scan-code keyboard events; `Journal` methods register one-shot waiters on the `JournalEventBus`.

| Method | Description |
|---|---|
| `Input.Press(key)` | Tap a key by ED key name (e.g. `"Key_Space"`) |
| `Input.Hold(key, ms)` | Hold a key for `ms` milliseconds |
| `Input.PressBinding(action)` | Press the primary keyboard binding for an ED action name |
| `Input.HoldBinding(action, ms)` | Hold the primary keyboard binding |
| `Input.Wait(ms)` | Delay scaled by the game input wait multiplier |
| `Input.GetClipboard()` | Read clipboard text (no permission gate) |
| `Input.SetClipboard(text)` | Write to clipboard |
| `Input.Paste()` | Send Ctrl+V |
| `Journal.WhenNext(eventType, timeoutMs)` | Await the next matching journal event (or null on timeout) |
| `Journal.WhenNextAny(eventTypes[], timeoutMs)` | Await the first of several event types |

Register `Journal.WhenNext` **before** the key press that triggers the event.

### External API Globals

Three built-in static helper classes call external APIs from scripts. Reference them via `using static`:

```csharp
using static SpanshGlobal;   // route planning and galaxy data
using static EdsmGlobal;     // EDSM system and commander data
using static InaraGlobal;    // Inara profile and market data
```

All methods are `async Task<JsonNode?>` and return null on error. API keys are read from `AppVars`. Requires the **Network** permission in Settings → Security.

### Security Sandbox

A syntax walker runs before every compilation and rejects: reflection APIs, `dynamic`, `unsafe`, `extern`, `DllImport`/`LibraryImport`, `Activator`, `AppDomain`, and `Assembly.Load*`. File system, network, process execution, reflection, and game input access are each gated by a separate opt-in permission in Settings.

---

## Solution Structure

```
EliteDangerousAI.sln
├── EDAI.Core/               Business logic, services, models, interfaces
│   ├── Journal/             FileSystemWatcher, tail reader, parser, aux file reader
│   ├── OpenAI/              OpenAI client, Claude client, Whisper STT engine, response parser
│   ├── TTS/                 CompositeTtsService, EdgeTtsService, TtsService (SAPI), VoiceCacheService
│   ├── Pipeline/            Orchestrator, trigger matcher, voice trigger matcher, prompt builder,
│   │                        output dispatcher, action queue, journal event bus,
│   │                        config export, preset import service
│   ├── Scripting/           ScriptingService, GlobalScriptInjector, ScriptCommentExtractor,
│   │                        ScriptInputGlobal, ScriptJournalGlobal, global script export/preset
│   ├── Globals/             SpanshGlobal, EdsmGlobal, InaraGlobal (external API helpers)
│   ├── Input/               BindsParser, ScanCodeMap, SendInputHelper, KeyBinding,
│   │                        NullBindsReader, NullClipboardService
│   ├── Logging/             File logger provider, error service
│   ├── Models/              Shared data models (EventConfigurationModel, SettingsModel, …)
│   └── Interfaces/          All service contracts
├── EDAI.UI/                 WPF application
│   ├── Controls/            CodeSnippetPanel, JsonTextBox, ScriptEditor, HsvColorPicker,
│   │                        HelpIcon, EdaiTokenHighlighter, TokenCompletionProvider
│   ├── Converters/          XAML value converters
│   ├── Services/            NavigationService, TrayIconService, GlobalHotkeyService,
│   │                        VoiceInputService, NotificationOverlayService, DialogService,
│   │                        ClipboardService
│   ├── Validators/          Data annotation validators (JsonValidator)
│   ├── ViewModels/          MVVM ViewModels (CommunityToolkit.Mvvm source generators)
│   └── Views/               XAML windows (Main, Settings, Theme, EventConfig, Test,
│                            ScriptDesigner, NotificationOverlay, VoiceOverlay, History, …)
├── EDAI.Data/               EF Core + SQLite data layer
│   ├── Entities/            EF Core entity classes
│   ├── Repositories/        Repository pattern implementations
│   └── Migrations/          EF Core migrations (auto-applied on startup)
└── EDAI.Tests/              Unit tests (xUnit)
    └──                      Journal parsing, trigger matching, voice trigger matching,
                             prompt building, response parsing, action queue, journal event bus,
                             scripting validation and execution, game input, TTS cache,
                             config export, repository tests
```

---

## Technology Stack

| Layer | Technology |
|---|---|
| Language | C# / .NET 10 |
| UI | WPF + MVVM (CommunityToolkit.Mvvm source generators) |
| UI Library | Material Design in XAML (MaterialDesignThemes 5.x) |
| AI — OpenAI | OpenAI .NET SDK v2 |
| AI — Claude | Raw `HttpClient` against `api.anthropic.com` (no Anthropic SDK) |
| Speech-to-Text | OpenAI Whisper API (online) · System.Speech (SAPI, offline) |
| TTS — Neural | Edge Neural Voices via WebSocket (`HttpMessageInvoker` / `SocketsHttpHandler`) |
| TTS — Offline | System.Speech.Synthesis (Windows SAPI, built-in) |
| Scripting | Microsoft.CodeAnalysis.CSharp.Scripting (Roslyn) |
| Script Editor | AvalonEdit |
| Database | SQLite via EF Core 10 |
| Secrets | Windows DPAPI (`ProtectedData.CurrentUser`) |
| DI Container | Microsoft.Extensions.DependencyInjection |
| Logging | Microsoft.Extensions.Logging → flat file (EDAI.log) |
| Packaging | Velopack (auto-update) |

---

## Data Files

Created next to the application executable on first run:

| File / Folder | Purpose |
|---|---|
| `EDAI.db` | SQLite database — settings, event configs, categories, session history, response logs, code snippets, global scripts |
| `EDAI.log` | Flat-file log — `[timestamp] [LEVEL] [source] message` |
| `session.json` | Persistent key-value store written by scripts; created on first write |
| `voice_cache/` | Edge TTS mp3 files sharded into 2-char subdirs; keyed by SHA-256 of phrase + voice + prosody |
| `Presets/` | Bundled preset `.edai.json` config files; scanned on each startup |

### Database Tables

| Table | Contents |
|---|---|
| `Settings` | Singleton row: all application settings including API keys (encrypted), theme, fonts, window position, voice input settings |
| `Categories` | User-defined categories for organising event configurations |
| `EventConfigurations` | All pipeline configurations including scripts, TTS settings, priority, and `PipelineId` for preset matching |
| `GlobalScripts` | User-defined shared C# static classes |
| `CodeSnippets` | Script code snippet library with categories and sort order |
| `SessionHistory` | One record per play session (detected via `LoadGame` journal event) |
| `ResponseLogs` | One record per AI response: full prompt sent, raw AI reply, formatted output |
| `ConversationHistory` | Rolling conversation history for the voice AI fallback path; pruned to configured max turns and age |
| `AppVars` | User-configurable key-value store; system entries for Spansh/EDSM/Inara credentials; secret values DPAPI-encrypted |

---

## Privacy

- OpenAI and Anthropic Claude API keys are encrypted with Windows DPAPI (bound to your Windows user account) before being stored in `EDAI.db`. They are never written in plain text anywhere.
- Journal event data is sent to OpenAI or Claude **only** for events you have explicitly configured. All other journal lines are parsed locally and immediately discarded.
- Auxiliary game files (Status.json, Market.json, etc.) are read locally only — they are never transmitted anywhere except as part of an AI prompt you have explicitly configured.
- Voice audio is sent to OpenAI Whisper for transcription if you use the Whisper STT engine. Use the SAPI engine in Settings if you prefer fully offline transcription.
- Edge TTS audio is synthesised via Microsoft's cloud service. Synthesised audio is cached locally so each unique phrase is only sent once.
- Scripts that use `SpanshGlobal`, `EdsmGlobal`, or `InaraGlobal` make HTTP requests to those services. These calls only happen when your own scripts explicitly invoke them; no data is sent automatically.
- No telemetry, analytics, or external communication of any kind beyond the configured AI API calls, TTS synthesis, and script-initiated external API calls.

---

## License

MIT — see [LICENSE](LICENSE) for details.
