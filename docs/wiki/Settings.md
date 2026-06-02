# Settings

Open the Settings window from the main toolbar gear icon or **Tools → Settings**.

---

## General

| Setting | Description |
|---|---|
| **Minimize to Tray** | When closing the main window, minimize to the system tray instead of exiting. Exit via the tray icon or Shift+X. |
| **Always on Top** | Keep the EDAI window above other windows. |
| **Show Splash Screen** | Show the splash screen on startup. |
| **Journal Folder** | Path to your Elite Dangerous journal files. Default: `%USERPROFILE%\Saved Games\Frontier Developments\Elite Dangerous`. |
| **Response Log Retention** | Maximum number of response log entries to keep. Older entries are pruned automatically. |
| **Window Positions** | Button to reset all window positions to defaults. |

---

## AI

| Setting | Description |
|---|---|
| **OpenAI API Key** | API key for OpenAI GPT models. |
| **Claude API Key** | API key for Anthropic Claude models. |
| **Gemini API Key** | API key for Google Gemini models. |
| **Default Model** | Model used for all configs without a Model Override. See [AI Providers](AI-Providers) for model name formats. |
| **System Persona** | System prompt sent to the AI before every user message. Defines the AI's personality and behaviour. |

---

## TTS

| Setting | Description |
|---|---|
| **TTS Enabled** | Master switch for text-to-speech. |
| **TTS Engine** | `SAPI` (offline) or `Edge Neural` (online). |
| **SAPI Voice** | Voice used when engine is SAPI. |
| **Edge Language** | Language/locale for Edge Neural (e.g. `en-US`). |
| **Edge Voice** | Specific Edge Neural voice name. |
| **Edge Rate** | App-wide speaking rate offset for Edge Neural. |
| **Edge Pitch** | App-wide pitch offset for Edge Neural. |
| **Voice Cache** | Shows cache size. Clear button removes all cached audio files. |

See [Text-to-Speech](TTS) for full TTS documentation.

---

## Theme

| Setting | Description |
|---|---|
| **Font Family** | Application-wide font. |
| **Font Size** | Application-wide font size. |
| **Theme Customization** | Opens the theme editor for colours, accents, and brush overrides. |

---

## Presets

| Setting | Description |
|---|---|
| **Preset Auto-Import** | Scan for new/updated presets on every startup. |
| **New Config Behaviour** | `Never` · `Automatic` · `Prompt` — what to do when a new preset is found. |
| **Updated Config Behaviour** | `Never` · `Automatic` · `Prompt` — what to do when an existing preset has been updated. |

See [Presets](Presets) for full preset documentation.

---

## Notifications

| Setting | Description |
|---|---|
| **Overlay Notifications Enabled** | Master switch for the popup notification overlay. |
| **Display Duration (seconds)** | How long each notification stays visible. |
| **Max Stack** | Maximum number of notifications visible at once. |

---

## Voice

| Setting | Description |
|---|---|
| **Voice Input Enabled** | Enable voice command listening. |
| **Voice Overlay** | Show the small voice state HUD during voice input. |
| **Activation Hotkey** | Global hotkey that starts/stops voice listening. |
| **Microphone** | Audio input device for voice recording. |
| **STT Engine** | `Whisper` (OpenAI, requires API key) or `SAPI` (offline). |
| **Max Recording (seconds)** | Maximum recording duration before auto-stop. |
| **Audio Cues** | Play a sound when recording starts and stops. |
| **PTT Mode** | `Toggle` (press to start, press to stop) or `Hold` (hold to record). |
| **Voice AI Model** | Model used for conversational fallback AI calls. |
| **Voice AI Context Prompt** | Additional instructions prepended to conversational AI calls. |
| **Include auxiliary files** | Which game data files to include in conversational AI calls. |
| **Include Session Keys** | Session variable keys included in conversational AI calls. |
| **TTS Voice Mode / Override** | Voice settings for the voice AI fallback response. |
| **Conversation History Max Turns** | How many turns of history to include. See [Conversation Memory](Conversation-Memory). |
| **Conversation History Max Age (hours)** | How old a turn can be before it is excluded. |

---

## Scripting

| Setting | Description |
|---|---|
| **File System** | Allow scripts to use `System.IO`. |
| **Network** | Allow scripts to use `System.Net.Http` (required for external API globals). |
| **Process Execution** | Allow scripts to use `System.Diagnostics`. |
| **Reflection** | Allow limited use of `System.Reflection`. |
| **Allow Game Input** | Enable `Input.*` and `Journal.*` globals in process scripts. |
| **Input Timing** | `Slow` (1.5×) · `Normal` (1.0×) · `Fast` (0.7×) — scales all `Input.Wait()` durations. |

See [Scripting — Permissions](Scripting#permissions) for details.

---

## App Vars

Manage the persistent key-value store for API keys and user values.

See [App Vars](App-Vars) for full documentation.
