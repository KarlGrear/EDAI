# Getting Started

## Installation

1. Download the latest release from the [Releases page](https://github.com/KarlGrear/EDAI/releases).
2. Run the installer. EDAI installs to your user profile and updates automatically via Velopack.
3. On first launch, accept the terms of use.

---

## Initial Setup

### 1. Journal Path

EDAI needs to find your Elite Dangerous journal files. The default path is:

```
%USERPROFILE%\Saved Games\Frontier Developments\Elite Dangerous
```

If your journal files are elsewhere, set the path in **Settings → General → Journal Folder**.

### 2. AI Provider API Key

At least one API key is required for AI-powered event responses. Set keys in **Settings → AI**:

- **OpenAI API Key** — for GPT models
- **Claude API Key** — for Anthropic Claude models
- **Gemini API Key** — for Google Gemini models

Keys are encrypted with Windows DPAPI and never stored in plain text.

See [AI Providers](AI-Providers) for details on models and routing.

### 3. Text-to-Speech

TTS is optional but recommended. Configure it in **Settings → TTS**:

- **SAPI** — offline, uses Windows built-in voices. No key required.
- **Edge Neural** — high-quality online voices via Microsoft Edge. No key required.

See [Text-to-Speech](TTS) for full configuration.

---

## Your First Event Configuration

1. Click **Add** in the main toolbar (or press the + button).
2. Set a **Title** (e.g. "FSD Jump Briefing").
3. Set **Trigger Event** to `FSDJump`.
4. Set **Processing Mode** to `AI`.
5. Write a **Prompt** — e.g. `Briefly describe where I've just jumped to and what's interesting here.`
6. Click **Save**.

When you next jump to a new system in Elite Dangerous, EDAI will send the jump event data to your configured AI and read the response aloud.

---

## Presets

EDAI ships with a library of ready-made event configurations called **Presets**. On first run these are imported automatically. You can review and enable them from the main window.

See [Presets](Presets) for details.

---

## Files on Disk

All EDAI data lives next to the executable:

| File / Folder | Purpose |
|---|---|
| `EDAI.db` | SQLite database — all your configurations and settings |
| `EDAI.log` | Application log |
| `voice_cache/` | Cached Edge TTS audio files |
| `session.json` | Current session state (mutable, read by scripts) |
| `Presets/` | Bundled preset configuration files |
