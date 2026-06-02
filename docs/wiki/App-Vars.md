# App Vars

App Vars are a persistent key-value store for user-configurable values: API keys for external services, personal preferences, and anything your scripts need to read at runtime.

---

## Managing App Vars

Open **Settings → App Vars**. The grid shows all current entries. The **Value** column is editable inline.

To add a new entry, fill in the form at the bottom of the tab and click **Add**.

To delete an entry, select it and click **Delete**. System entries cannot be deleted.

---

## System Entries

Four system entries are seeded automatically on first run:

| Key | Purpose |
|---|---|
| `SPANSH_API_KEY` | Spansh API authentication |
| `EDSM_API_KEY` | EDSM API authentication |
| `EDSM_COMMANDER_NAME` | Your EDSM commander name (used by `EdsmGlobal.GetPositionFromLogs()`) |
| `INARA_API_KEY` | Inara API authentication |

System entries have their **Is System** flag set and cannot be deleted from the UI. Set their values if you use the corresponding external API globals in scripts.

---

## Secret Values

Entries marked as **Secret** have their values encrypted with Windows DPAPI before being stored. The plain value is always shown in the UI and exposed to scripts — encryption is only at the storage layer.

Mark any entry as secret if it contains an API key or password.

---

## Using App Vars in Scripts

App Vars are available in all scripts as the `AppVars` dictionary:

```csharp
var apiKey = AppVars["SPANSH_API_KEY"];
if (string.IsNullOrEmpty(apiKey))
{
    Result.Announcement = "Spansh API key not configured.";
    return;
}
```

- `AppVars` is `IReadOnlyDictionary<string, string?>`.
- Values are pre-decrypted — no decryption needed in scripts.
- The dictionary is never null; it is empty if no entries exist.
- Keys are case-sensitive.

The external API globals (`SpanshGlobal`, `EdsmGlobal`, `InaraGlobal`) read their API keys from App Vars automatically — you don't need to pass them manually.
