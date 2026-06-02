# Voice Triggers

EDAI can fire event configurations from spoken commands in addition to — or instead of — journal events.

---

## Enabling Voice Input

1. Open **Settings → Voice**.
2. Enable **Voice Input**.
3. Set an **Activation Hotkey** (e.g. `Ctrl+Shift+V`).
4. Select a **Microphone** from the dropdown.
5. Choose a **Speech-to-Text Engine** (Whisper or SAPI — see below).

---

## Trigger Type

Each event configuration has a **Trigger Type** that controls how it can fire:

| Value | Fires from |
|---|---|
| **Journal Event** | Journal events only (default) |
| **Voice** | Voice commands only |
| **Both** | Either journal event or voice command |

Set this in the event config editor.

---

## Voice Trigger Patterns

When **Trigger Type** is `Voice` or `Both`, the **Voice Trigger Patterns** field defines what spoken phrases fire the config. Each line is an independent pattern — any one match fires the config.

---

## Pattern Modes

### Simple Mode

Words in the pattern must appear in the transcript in left-to-right order. Gaps between words are fine — they don't need to be adjacent.

- Words wrapped in `[square brackets]` are **optional** — the match succeeds whether they appear or not.
- Matching is case-insensitive.

Examples:

| Pattern | Matches |
|---|---|
| `jump to system` | "jump to the next system", "jump to system now" |
| `[please] boost` | "please boost", "boost now", "can you please boost" |
| `deploy [landing] gear` | "deploy landing gear", "deploy gear" |

### Regex Mode

Each line is a .NET regular expression tested with `RegexOptions.IgnoreCase`. Invalid pattern lines are silently skipped.

Examples:

| Pattern | Matches |
|---|---|
| `\bjump\b` | Any transcript containing the word "jump" |
| `^(boost\|afterburner)` | Transcripts starting with "boost" or "afterburner" |
| `deploy (hard)?points` | "deploy hardpoints" or "deploy points" |

---

## Speech-to-Text Engines

### Whisper (OpenAI)

High-accuracy transcription via the OpenAI Whisper API. Requires a valid **OpenAI API Key** in Settings → AI. Incurs API usage costs.

### SAPI (Offline)

Uses Windows built-in speech recognition. Free, no API key, works offline. Accuracy depends on your system's SAPI configuration.

---

## Conversational Fallback

If no voice trigger patterns match the transcribed text, EDAI falls back to a **conversational AI call** using the voice AI settings configured in Settings → Voice. The AI response is spoken aloud and stored in [Conversation Memory](Conversation-Memory).

This lets you ask the AI free-form questions without configuring a specific pattern for every possible phrase.

---

## Voice Overlay

When voice input is active, a small overlay HUD shows the current state:

| State | Meaning |
|---|---|
| **Listening** | Hotkey is held; recording in progress |
| **Transcribing** | Audio uploaded; waiting for STT result |
| **Thinking** | Matched config or fallback AI call in progress |
| **Idle** | Not active |

The overlay position, opacity, and scale are configurable in **Settings → Voice**.

---

## Push-to-Talk Modes

| Mode | Behaviour |
|---|---|
| **Toggle** | Press hotkey to start listening; press again to stop and process |
| **Hold** | Hold hotkey to listen; release to stop and process |
