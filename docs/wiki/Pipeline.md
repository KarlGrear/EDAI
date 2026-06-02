# Pipeline

The pipeline is the processing chain that runs for every event that matches a configured trigger. Understanding it helps you predict what EDAI will do and why.

---

## Flow

```
Journal Event / Voice Command
        │
        ▼
  TriggerMatcher
  (finds matching configs)
        │
        ▼ (per config, serialised)
  Cooldown Check
  (skip if too soon)
        │
        ▼
  Condition Script (optional)
  (skip if returns false)
        │
        ▼
  Process
  ┌─────────────────────────────┐
  │ AI   → PromptBuilder → AI   │
  │ Script → Roslyn execution   │
  │ None → (nothing)            │
  └─────────────────────────────┘
        │
        ▼
  ResponseParser
  (extracts Display + Announcement)
        │
        ▼
  OutputDispatcher (Action Queue)
  ├─ Display panel update
  ├─ Overlay notification (if enabled)
  ├─ TTS announcement
  └─ Response log write
```

---

## Trigger Matching

The `TriggerMatcher` loads all enabled configs and returns those whose `Trigger Event` matches the incoming journal event type (case-insensitive).

- Configs with **Trigger Type = Voice** are excluded — they only fire from voice commands.
- Configs with **Trigger Type = Journal Event** or **Both** are included.

Multiple configs can match the same event. They run concurrently (one per config), but triggers within the same config are serialised — a new trigger for a config waits for the previous one to finish.

---

## Cooldown Check

After matching, each config checks whether its cooldown period has elapsed since the last time it fired. If the cooldown is still active, the trigger is discarded silently.

Set **Trigger Cooldown** to `0` on the config to disable cooldown entirely.

---

## Condition Script

If the config has a **Trigger Condition Script**, it runs before any processing. It must return a `bool`. If it returns `false`, the pipeline stops for this config — nothing is processed, displayed, or announced.

See [Scripting — Condition Scripts](Scripting#condition-scripts).

---

## Processing Modes

### AI Mode

1. `PromptBuilder` assembles the full user message:
   - Config prompt text
   - Triggering event JSON
   - Any enabled auxiliary files (Status, NavRoute, Market, etc.)
   - Any included session variables
   - A schema instruction telling the model to respond with `{"Display": "...", "Announcement": "..."}`
2. The assembled prompt is sent to the configured AI provider.
3. The raw JSON response is stored and passed to the parser.

### Script Mode

The C# process script runs directly. It populates `Result.Display` and/or `Result.Announcement` as side effects. The result is serialised to JSON and passed to the parser identically to an AI response.

See [Scripting](Scripting) for the full scripting reference.

### None Mode

No processing occurs. The pipeline jumps directly to the output dispatcher. Useful when you only want a display title or overlay, driven by the config's display options alone.

---

## Response Format

All processors — AI and Script alike — produce output in the same JSON format:

```json
{
  "Display": "Text shown in the main response panel",
  "Announcement": "Text spoken aloud via TTS"
}
```

Either field can be empty or absent. If both are empty and `DisplayTitle` is not set, no output is produced.

---

## Output Dispatcher

The output dispatcher runs on the global Action Queue — a priority FIFO that serialises all output operations. Steps in order:

1. **Display** — updates the main response panel if `Display` is non-empty or `DisplayTitle` is true.
2. **Overlay** — shows the notification popup if `ShowOverlayNotification` is true.
3. **Announce** — applies voice override settings, then speaks `Announcement` via TTS. The next queued action waits for speech to finish.
4. **Persist** — writes a response log entry to the database.

### Priority

Higher-priority actions preempt lower-priority ones in the queue. If a `Critical` config fires while a `Low` config is mid-speech, the `Low` announcement is interrupted and the `Critical` one plays immediately.

See [Event Configurations — Priority](Event-Configurations#priority) for priority levels.
