# Presets

Presets are bundled event configurations shipped with EDAI. They cover common Elite Dangerous activities and provide a starting point you can customise.

---

## Bundled Presets

Presets are organised by category and stored in the `Presets/` folder next to the executable. They are plain `.edai.json` files and can be opened in any text editor.

Categories include:

- **Navigation** — jump arrivals, route completion, fuel scooping
- **Combat** — target acquired, shields, hull damage, kill events
- **Exploration** — scan results, first discoveries, planetary approaches
- **Station** — docking, market arrivals, mission completion
- **Input** — voice-triggered keyboard automation (fire weapons, boost, supercruise, etc.)

---

## First-Run Import

On first launch, all bundled presets are imported automatically. They appear in the main configuration list, **disabled by default**. Enable the ones you want.

---

## Auto-Import on Startup

When **Preset Auto-Import** is enabled (Settings → Presets), EDAI checks for new or updated presets every time it starts.

Each preset has a stable **Pipeline ID** (a GUID) and a **Last Modified** timestamp. On startup:

- **New presets** (Pipeline ID not in database) → added
- **Updated presets** (same Pipeline ID, newer timestamp) → updated
- **Current presets** (same or older timestamp) → skipped

### Import Behaviour

Control what happens for new and updated presets separately in **Settings → Presets**:

| Setting | Options |
|---|---|
| **New Config Behaviour** | `Never` · `Automatic` · `Prompt` |
| **Updated Config Behaviour** | `Never` · `Automatic` · `Prompt` |

`Prompt` shows a dialog listing the changes and lets you choose which to apply.

---

## Exporting Configurations

Any event configuration can be exported to an `.edai.json` file from the config's context menu in the main list. Exported files can be shared, committed to version control, or re-imported.

---

## Importing Configurations

Drag an `.edai.json` file onto the main window, or use **File → Import Config**. The imported config is added to the database and appears in the list disabled — enable it when ready.

If a config with the same **Pipeline ID** already exists, you are prompted to update or skip.

---

## Preset File Format

Preset files use the `.edai.json` extension. The format is:

```json
{
  "edaiExportVersion": "1.0",
  "exportedAt": "2026-01-01T00:00:00Z",
  "configuration": {
    "title": "FSD Jump Briefing",
    "categoryName": "Navigation",
    "isEnabled": false,
    "triggerEvent": "FSDJump",
    "processingType": "Ai",
    "prompt": "...",
    "pipelineId": "xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx",
    "lastModified": "2026-01-01T00:00:00Z"
  }
}
```

The `pipelineId` field is the stable identity used to match presets across imports. If you create a custom preset to share, generate a unique GUID for this field.
