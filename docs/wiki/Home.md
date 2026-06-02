# Elite Dangerous AI (EDAI) — Wiki

EDAI is a Windows desktop companion for Elite Dangerous. It watches your journal files, routes configured events through an AI provider (OpenAI, Claude, or Gemini), and reads the responses aloud via text-to-speech. Every feature is opt-in — nothing triggers unless you configure it.

---

## Quick Navigation

| Topic | Description |
|---|---|
| [Getting Started](Getting-Started) | Install, connect your journal, add your first event |
| [Event Configurations](Event-Configurations) | The core unit of EDAI — what fires, how, and when |
| [Pipeline](Pipeline) | How an event flows from trigger to spoken response |
| [Scripting](Scripting) | Write C# scripts to replace or augment AI responses |
| [Scripting Globals](Scripting-Globals) | Full reference for all variables and methods available in scripts |
| [Voice Triggers](Voice-Triggers) | Fire configs from spoken commands |
| [AI Providers](AI-Providers) | OpenAI, Claude, Gemini — keys, models, routing |
| [Text-to-Speech](TTS) | SAPI and Edge Neural voices, prosody, per-config overrides |
| [Conversation Memory](Conversation-Memory) | Rolling voice AI history |
| [Presets](Presets) | Bundled and imported event configuration packages |
| [App Vars](App-Vars) | Persistent key-value store for API keys and user values |
| [Code Snippets](Code-Snippets) | Reusable script fragments in the Script Designer |
| [Settings](Settings) | Full settings reference |

---

## Key Concepts

**Event Configuration** — a rule that says "when journal event X happens, do Y". Y can be an AI call, a C# script, or nothing (display/announce only).

**Pipeline** — the processing chain a trigger runs through: condition check → process (AI or script) → parse response → display + announce.

**Action Queue** — all output (display, TTS, response log writes) is serialised through a priority FIFO queue. Higher-priority configs interrupt lower-priority ones mid-speech.

**Presets** — bundled configurations shipped with the app. Imported automatically on first run; updated configs can be re-imported on subsequent starts.
