# Event Configurations

An event configuration is the core unit of EDAI. Each one defines a trigger condition and what to do when that condition fires.

---

## General Fields

| Field | Description |
|---|---|
| **Title** | Display name shown in the main list and used as the spoken title when "Speak Title" is enabled |
| **Description** | Optional notes — not used by the pipeline |
| **Category** | Groups configs in the main list. Create categories from the Category menu |
| **Enabled** | Disabled configs are never triggered |

---

## Trigger Type

Controls what can fire this configuration.

| Value | Fires from |
|---|---|
| **Journal Event** | Journal file events only (default) |
| **Voice** | Spoken commands only — see [Voice Triggers](Voice-Triggers) |
| **Both** | Either journal event or spoken command |

---

## Journal Event Trigger

When **Trigger Type** is `Journal Event` or `Both`, this field specifies which journal event name fires the config. Examples: `FSDJump`, `Docked`, `ScanDetailed`, `ShipTargeted`.

Event names are case-insensitive and match the Elite Dangerous journal specification exactly.

---

## Cooldown

The minimum time in milliseconds that must pass between two firings of the same config. Set to `0` to disable cooldown.

Useful for events that fire repeatedly (e.g. `ScanDetailed` during a detailed scan) when you only want one response per session.

---

## Trigger Condition Script

An optional C# script that runs before processing. If it returns `false`, the pipeline stops and nothing is processed for this trigger.

See [Scripting — Condition Scripts](Scripting#condition-scripts) for details and examples.

---

## Processing Mode

Determines what happens when the trigger fires.

| Mode | Description |
|---|---|
| **AI** | Sends a prompt to your configured AI provider. The prompt is assembled from the config's Prompt field plus any included auxiliary files. |
| **Script** | Runs a C# process script. The script populates `Result.Display` and `Result.Announcement` directly — no AI call is made. |
| **None** | No processing — useful when you only want to display a static title or drive a condition-only flow. |

See [Pipeline](Pipeline) for the full processing flow and [Scripting](Scripting) for the Script mode.

---

## AI Prompt

The user message sent to the AI when **Processing Mode** is `AI`. The journal event JSON is automatically appended to provide context.

See [AI Providers — Prompt Structure](AI-Providers#prompt-structure) for what the full assembled message contains.

---

## Model Override

Overrides the app-wide default AI model for this specific config. Leave blank to use the default set in **Settings → AI**.

Examples: `gpt-4o`, `claude-opus-4-7`, `gemini-2.0-flash`. The provider is inferred from the model name prefix.

See [AI Providers](AI-Providers) for provider routing rules.

---

## Additional Context

Auxiliary game data files that are appended to the AI prompt. Enabling these gives the AI real-time information about your ship, location, and market.

| Option | File appended |
|---|---|
| Status | `Status.json` — current ship state, flags, fuel, cargo |
| Nav Route | `NavRoute.json` — current plotted route |
| Market | `Market.json` — current station commodity prices |
| Outfitting | `Outfitting.json` — available ship modules at current station |
| Shipyard | `Shipyard.json` — available ships at current station |
| Ship Locker | `ShipLocker.json` — on-foot inventory |
| Modules Info | `ModulesInfo.json` — installed modules on your current ship |

Only enable files that are relevant to the trigger — unnecessary data increases token usage.

---

## Session Variables

A list of session variable keys whose current values are included in the AI prompt. Session variables are set by scripts via `SetSession(key, value)` and stored in `session.json`.

---

## Priority

Controls where this config sits in the output queue relative to other configs firing at the same time.

| Value | Use case |
|---|---|
| **Low** | Background flavour — fine to be interrupted |
| **Medium** | Standard responses (default) |
| **High** | Important alerts |
| **Critical** | Emergency — interrupts everything |

Higher-priority announcements preempt lower-priority ones.

---

## Display Options

| Option | Description |
|---|---|
| **Show Title in Display** | Forces the display panel to show the config title even if the response has no display text |
| **Show Overlay Notification** | Shows a popup notification overlay when this config produces a response |

---

## TTS Options

| Option | Description |
|---|---|
| **Speak Title** | Prepends the config title to the spoken announcement |
| **Voice Mode** | `System Default` — use the app-wide voice; `Random` — pick a random available voice; `Specific` — use the named voice below |
| **Voice Override** | Voice name used when Voice Mode is `Specific` |
| **Rate Base / Variability** | Base speaking rate offset (%) ± a random amount up to the variability value |
| **Pitch Base / Variability** | Base pitch offset (Hz) ± a random amount up to the variability value |

Variability adds randomness to make repeated responses feel less mechanical.

See [Text-to-Speech](TTS) for full TTS reference.
