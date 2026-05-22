# EDAI Terminology Glossary

Terms used across the codebase, UI, and documentation — with notes on ambiguities that can trip up writers and users.

---

## Core Domain Terms

### Event Configuration (a.k.a. "Config")
The central concept of the app. A user-defined rule that says: "When journal event X fires, do Y." Contains the trigger definition, prompt or script, TTS settings, and output options.

**Ambiguity:** Called "config", "event config", "configuration", and "event configuration" interchangeably throughout the code and UI. The database entity is `EventConfigurationEntity`, the model is `EventConfigurationModel`, but in the UI it appears as simply a named item in a list. Documentation should pick one term — **"Event Configuration"** is the most precise — and stick to it.

---

### Journal Event
A structured JSON record written by Elite Dangerous to its journal log file when something happens in-game (e.g., `FSDJump`, `Docked`, `ScanBaryCentre`). Each event has a `"event"` field identifying its type.

**Ambiguity:** In the codebase, `ParsedJournalEvent` is the internal representation, but users only ever see the raw event type name (e.g. `"FSDJump"`). Documentation should clarify that users enter the event *type name*, not a full JSON object.

---

### Trigger Event
The journal event type name that an Event Configuration listens for. Stored as `TriggerEvent` (a plain string, e.g. `"FSDJump"`). One config = one trigger event type. Case-insensitive match.

**Ambiguity:** "Trigger" is used in three distinct senses in the app:
1. **Trigger Event** — the event type that activates a config (`TriggerEvent` property)
2. **Trigger Condition** — an optional C# script that gates whether the pipeline runs (`TriggerConditionScript`)
3. **Trigger Timeout** — the cooldown that prevents re-firing (`TriggerTimeoutMs`)

All three are in the same Event Configuration. Documentation must distinguish them clearly.

---

### Trigger Condition / Condition Script
An optional C# script (`TriggerConditionScript`) attached to an Event Configuration. Evaluated before any processing. Must return `bool`. When `false`, the pipeline skips this event entirely — no AI call, no script, no output.

**Ambiguity:** The property is called `TriggerConditionScript` in the model but is often referred to as just "condition script" in the UI. It is *not* the same as the Process Script (see below).

---

### Trigger Timeout (a.k.a. Cooldown)
`TriggerTimeoutMs` — a per-config millisecond value. After a config fires, it won't fire again until this duration has elapsed. `0` means no cooldown.

**Ambiguity:** The model stores this as `TriggerTimeoutMs` (milliseconds) but the UI exposes it as a number + unit dropdown (Milliseconds / Seconds / Minutes / Hours). The stored value and the displayed value are different units. Documentation should state both.

**In code:** `_lastTriggerTimes` dictionary, guarded by `_cooldownLock`.

---

### Processing Type
`ScriptProcessingType` enum — determines what happens after the trigger fires and the condition passes:

| Value | Meaning |
|---|---|
| `None` | No processing. No AI call, no script. Pipeline stops after condition check. |
| `Ai` | Send a built prompt to the configured AI model. Response is parsed for Display/Announcement. |
| `Script` | Run the Process Script (C# via Roslyn). `Result` object is serialized and parsed identically to an AI response. |

**Ambiguity:** `None` still allows `DisplayTitle` to fire a display event with just the config title — so "no processing" does not strictly mean "no output". This is non-obvious.

---

### Process Script
A C# script (`ProcessScript`) that runs when `ProcessingType = Script`. It receives the same globals as condition scripts plus a `Result` object it populates with `Display` and `Announcement` text. Output flows through the same parser as AI responses.

**Ambiguity:** "Script" alone is ambiguous — there are two script types (Condition Script and Process Script) and the Script Designer edits both. Always qualify: **Process Script** vs **Condition Script**.

---

### Prompt
The `Prompt` property on an Event Configuration — a plain-text user-written instruction sent to the AI as the "user message". Only used when `ProcessingType = Ai`.

**Ambiguity:** "Prompt" in LLM terminology often means the full context sent to the model. In EDAI, the *system prompt* (System Persona) is separate from the per-config `Prompt`. Documentation should distinguish:
- **System Persona** — global system-level instruction (Settings → System Persona)
- **Prompt** — per-config user-message instruction
- **Built Prompt** — what `PromptBuilder` assembles (includes the Prompt, triggering event JSON, aux files, session variables, and schema instruction) — internal, not user-facing

---

### Model Override
`ModelOverride` — an optional per-config AI model name that overrides the global default (`OpenAiModel` in Settings). Can be an OpenAI model ID (e.g. `gpt-4o`) or a Claude model ID (e.g. `claude-opus-4-7`). If `null`, the global default is used.

**Ambiguity:** The app supports both OpenAI and Claude, selected per-config by the model ID prefix (`"claude-"` = Claude). There is no explicit "AI provider" selector in Event Configuration — the provider is inferred from the model name. This is non-obvious in documentation.

---

### Display / Displayed Output
The text shown in the main EDAI response panel. Comes from the `Display` field in the AI/script response JSON. Stored internally as `AiResponse.DisplayedOutput`.

**Ambiguity:** The JSON field the AI is instructed to populate is `"Display"`, but the parsed property is `DisplayedOutput`. These are different names for the same thing across the pipeline. User-facing docs should use **Display**.

---

### Announcement / Announced Output
The text spoken aloud via TTS. Comes from the `Announcement` field in the AI/script response JSON. Stored internally as `AiResponse.AnnouncedOutput`.

**Ambiguity:** Same naming split as Display — JSON field is `"Announcement"`, parsed property is `AnnouncedOutput`. User-facing docs should use **Announcement**.

---

### Display Title (`DisplayTitle`)
When `true`, the Event Configuration's `Title` is always shown in the output panel, even if `Display` is empty. This means a config set to `ProcessingType = None` can still produce UI output.

**Ambiguity:** `DisplayTitle` sounds like "should the title be displayed" (as a UI label), but it actually controls whether the title is *injected into the response output*. Easy to misread.

---

### Announce Title (`AnnounceTitle`)
When `true`, the config's `Title` is prepended to the spoken `Announcement` text before TTS reads it.

---

### Show Tray Notification (`ShowTrayNotification`)
When `true`, fires a Windows system tray (taskbar notification area) popup when the config triggers.

---

## Pipeline Terms

### Pipeline
The sequence of stages that runs for each matched Event Configuration after a journal event is received:
1. Trigger Condition check
2. Process (Ai / Script / None)
3. Parse → Dispatch (Display, Announce, Persist)

**Ambiguity:** "Pipeline" is used loosely to mean both the overall concept and the internal `ConfigPipeline` queue (one per config). `ConfigPipeline` is an internal unbounded channel that serializes triggers for the same config. This internal meaning is not user-facing.

---

### Pipeline Context (`PipelineContext`)
Internal mutable state bag passed between pipeline stages for a single trigger. Not user-facing.

---

### Config Pipeline (`ConfigPipeline`)
Internal per-config channel queue. Multiple Event Configurations run concurrently; triggers for the *same* config are serialized (FIFO). Not user-facing.

---

### Action Queue
A global FIFO queue that serializes all output operations (display updates, TTS speech, response log writes). Ensures responses are presented in order even when multiple configs trigger simultaneously. Not user-facing.

---

### Response Log
A SQLite record written after each pipeline dispatch. Stores the config, event, display text, and announcement text. Viewable in the History/Log area of the UI.

**Ambiguity:** `ResponseLog` is the internal entity name. Ensure documentation doesn't confuse this with `EDAI.log` (the flat application log file).

---

### Session Variables (a.k.a. Session)
Key-value data stored in `session.json` next to the executable. Scripts can read and write session variables to pass state between pipeline runs. Available in AI prompts via `AiSessionKeys`.

**Ambiguity:** "Session" refers to the session variable store, not a user login session or Elite Dangerous game session. This is a persistent script data store that survives app restarts (until explicitly cleared).

---

### Session Keys (`AiSessionKeys`)
A list of session variable key names configured on an Event Configuration. When the AI processes this config, only the listed keys (and their values from `session.json`) are injected into the prompt. Controls which session data the AI can see.

---

## TTS Terms

### TTS (Text-to-Speech)
The system that reads `Announcement` text aloud. Two providers:

| Display Name | Code Name | Notes |
|---|---|---|
| Windows Speech (SAPI) | `"SAPI"` / `System.Speech.Synthesis` | Offline, built into Windows |
| Edge Neural Voices (Online) | `"EdgeNeural"` | Microsoft Edge TTS, free, requires internet |

**Ambiguity:** The provider selection is a string (`TtsProvider`) stored in settings, not a typed enum. Values are `"SAPI"` and `"EdgeNeural"` internally but displayed as full names in the UI.

---

### TTS Voice Mode (`TtsVoiceMode`)
Per-config voice selection behaviour:

| Value | Meaning |
|---|---|
| `SystemDefault` | Use whatever voice is configured in Settings |
| `Random` | Pick a random voice from the available list each time |
| `Specific` | Use the voice named in `TtsVoiceOverride` |

---

### TTS Voice Override (`TtsVoiceOverride`)
The specific voice name used when `TtsVoiceMode = Specific`. Ignored otherwise.

---

### Rate / Pitch (TTS Prosody)
Per-config speech prosody controls:

| Property | Meaning |
|---|---|
| `TtsRateBase` | Base speech rate offset (percentage points from normal) |
| `TtsRateVariability` | Max random ± added to the base rate each time |
| `TtsPitchBase` | Base pitch offset (Hz from normal) |
| `TtsPitchVariability` | Max random ± added to the base pitch each time |

The final rate = `TtsRateBase + random(-TtsRateVariability, +TtsRateVariability)`.

**Ambiguity:** "Rate" and "pitch" are offset values, not absolute values. `0` means "no change from the voice default", not "slowest" or "lowest". This is non-obvious in the UI.

---

### Voice Cache
The `voice_cache/` directory next to the executable. Edge TTS audio (mp3) is cached here keyed by a SHA-256 of the phrase + voice + language + rate + pitch. Prevents redundant network requests for identical speech.

---

## AI / Model Terms

### System Persona
A global setting (`SystemPersona` in Settings) that acts as the system-level instruction to the AI. Defaults to: *"You are EDAI, the onboard computer AI of an Elite Dangerous commander..."* Applied to every AI call regardless of which Event Configuration triggered it.

---

### AI Model (Global Default)
`OpenAiModel` in Settings — the default model used for all AI-mode Event Configurations that don't have a `ModelOverride`. Default: `gpt-4o`.

---

### Aux Files (AI Context)
Supplementary Elite Dangerous game state files that can be appended to the AI prompt. Each is a per-config boolean toggle:

| Property | File | Contents |
|---|---|---|
| `AiIncludeStatus` | `Status.json` | Current ship status (shields, fuel, gear, etc.) |
| `AiIncludeNavRoute` | `NavRoute.json` | Plotted route waypoints |
| `AiIncludeMarket` | `Market.json` | Commodity prices at current station |
| `AiIncludeOutfitting` | `Outfitting.json` | Available ship modules at current station |
| `AiIncludeShipyard` | `Shipyard.json` | Available ships at current station |
| `AiIncludeShipLocker` | `ShipLocker.json` | Commander's carried items (Odyssey) |
| `AiIncludeModulesInfo` | `ModulesInfo.json` | Currently installed ship modules |

**Ambiguity:** These are called "AI Include" flags because they only affect AI-mode configs, but the underlying files are also available as script globals in Script-mode configs. The naming implies they are AI-only when they are not.

---

### Schema Instruction
An internal-only string appended to every AI prompt instructing the model to respond with `{"Display": "...", "Announcement": "..."}` JSON. Never shown to the user.

---

## Scripting Terms

### Script Globals
Variables automatically injected into every script at runtime:

| Variable | Type | Description |
|---|---|---|
| `Trigger` | `JsonNode` | The journal event that fired |
| `Secondary` | `JsonArray` | Reserved; always empty |
| `NavRoute` | `JsonNode?` | NavRoute.json contents (null if file absent) |
| `Status` | `JsonNode?` | Status.json contents |
| `Market` | `JsonNode?` | Market.json contents |
| `Outfitting` | `JsonNode?` | Outfitting.json contents |
| `Shipyard` | `JsonNode?` | Shipyard.json contents |
| `ShipLocker` | `JsonNode?` | ShipLocker.json contents |
| `ModulesInfo` | `JsonNode?` | ModulesInfo.json contents |
| `Session` | `JsonNode?` | session.json (re-read on every access) |
| `Result` | `ScriptResult` | **Process scripts only** — populate to produce output |

**Ambiguity:** `Secondary` is present in the API surface but always an empty array. It is reserved for future use but may confuse script authors who wonder what it contains.

---

### ScriptResult
The output object process scripts write to. Three usable properties:

| Property | Effect |
|---|---|
| `Result.Display` | Sets the text shown in the UI |
| `Result.Announcement` | Sets the text spoken aloud |
| `Result["key"] = value` | Custom fields — serialized to JSON but **not consumed** by the app |

**Ambiguity:** Custom indexed fields (e.g. `Result["MyData"] = "..."`) are silently ignored downstream. They appear in the raw JSON but produce no output. This is a footgun for script authors who expect custom fields to do something.

---

### ScriptResult.ToJson()
Serializes `ScriptResult` to the same `{"Display": "...", "Announcement": "..."}` format the AI returns. This is how script output and AI output are treated identically by the parser.

---

### Scripting Permissions
Four opt-in namespaces unlockable in Settings → Scripting:

| Setting | Unlocks | Risk |
|---|---|---|
| Allow File System | `System.IO` | Script can read/write disk |
| Allow Network | `System.Net.Http` | Script can make HTTP requests |
| Allow Process Execution | `System.Diagnostics` | Script can launch processes |
| Allow Reflection | `System.Reflection` | Script can inspect types (partial — walker still blocks dangerous members) |

All default to **off**. Enabling any of these is a trust decision — user-written scripts only.

---

### Security Walker
An internal Roslyn syntax analysis pass run on every script before compilation. Blocks use of reflection APIs, `dynamic`, `unsafe`, P/Invoke (`DllImport`/`LibraryImport`), and `AppDomain` regardless of permission settings. Not user-facing but relevant to documenting scripting limitations.

---

### Script Designer
The editor window for writing and testing Condition Scripts and Process Scripts. Contains:
- **Left panel**: AvalonEdit code editor with Roslyn error highlighting
- **Center panel**: Test Trigger JSON input, output panel, globals reference
- **Right sidebar**: Code Snippets panel (Process Scripts only)

---

### Code Snippets
A persistent, database-backed library of reusable C# script fragments shown in the Script Designer sidebar. Organized into named groups (Separators). Drag a snippet to the editor to insert it at the caret. Ships with ~42 built-in snippets across 8 categories.

---

### Code Snippet Item Types

| Type | Meaning |
|---|---|
| `Snippet` | A reusable code fragment |
| `Separator` | A named group header; collapses/expands child snippets |

---

### Test Trigger JSON
`TestTriggerJson` — sample journal event JSON stored on an Event Configuration. Used in Script Designer to simulate a trigger without the game running. Defaults to `{"event": "TestEvent", "StarSystem": "Sol"}`.

**Ambiguity:** This is stored on the config but edited in the Script Designer — users may not realize it persists back to the config.

---

## Settings / App Terms

### Category
An optional grouping applied to Event Configurations. Stored as `CategoryId`/`CategoryName`. Used for display organization only — no effect on pipeline behaviour.

---

### Title
The human-readable name of an Event Configuration (`Title` property). Shown in lists, used as `DisplayTitle` output, and prepended to announcements when `AnnounceTitle = true`.

---

### Description
Optional free-text notes on an Event Configuration (`Description`). Not shown in responses or spoken — informational only for the user.

---

### Journal Path
`JournalPath` in Settings — the directory EDAI watches for Elite Dangerous journal files. Default: `%USERPROFILE%\Saved Games\Frontier Developments\Elite Dangerous`.

---

### EDAI.db
The SQLite database file stored next to the executable. Holds Event Configurations, Response Logs, Code Snippets, Settings, and Categories. Managed by EF Core migrations.

---

### EDAI.log
The flat application log file stored next to the executable. Separate from `EDAI.db`. Not to be confused with "Response Log" (the per-trigger DB record).

---

### Voice Cache (`voice_cache/`)
Directory next to the executable. Contains cached Edge TTS audio mp3 files. Safe to delete — files regenerate on next use. Cleared via Settings → Clear Voice Cache.

---

### session.json
A JSON key-value file stored next to the executable. The persistent store for session variables written by scripts. Cleared via Settings → Clear Session. Re-read on every script `Session` property access.

---

## Known Naming Ambiguities — Summary

| Ambiguous Term | What it could mean | Recommended documentation term |
|---|---|---|
| "Config" | Any settings object; specifically an Event Configuration | **Event Configuration** |
| "Trigger" | The event type; the condition script; the cooldown | Qualify: **Trigger Event**, **Trigger Condition**, **Trigger Timeout** |
| "Script" | Condition Script or Process Script | Always qualify with type |
| "Prompt" | System Persona; per-config Prompt; the full built prompt | **System Persona** / **Prompt** / avoid "built prompt" in user docs |
| "Session" | User login session; game session; EDAI session variable store | **Session Variables** |
| "Rate" / "Pitch" | Absolute values vs offset values | Clarify these are **offsets**, not absolute |
| "AI Include" flags | Imply AI-only, but files are also available to scripts | Consider renaming to **Context Files** in user docs |
| "Display" | The JSON field name; the parsed property name; the UI action | Use **Display** consistently; avoid `DisplayedOutput` in user docs |
| "Announcement" | The JSON field; the parsed property; the TTS action | Use **Announcement** consistently; avoid `AnnouncedOutput` in user docs |
| "Response Log" vs "EDAI.log" | DB record of a single trigger vs the app log file | **Response Log** (in-app DB) vs **Application Log** (EDAI.log) |
| `Secondary` global | Suggests secondary events exist; always empty | Document as reserved/unused for now |
| `ScriptResult` custom fields | Appear in JSON output but are silently ignored | Clearly document as "not consumed" |
