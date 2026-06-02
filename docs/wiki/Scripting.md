# Scripting

EDAI supports C# scripts powered by Roslyn. Scripts let you compute custom responses, read game state, send keyboard input, and react to journal events — without AI involvement if you choose.

---

## Script Types

There are exactly two script types. They have different purposes, different return types, and different globals available.

### Condition Scripts

Set on the **Trigger Condition Script** field of an event configuration. Runs before any processing. Must return a `bool`.

- Return `true` → pipeline continues normally.
- Return `false` → pipeline stops; nothing is processed, displayed, or announced.

Example — only fire when shields are down:

```csharp
return Status?["Flags"] is JsonNode flags && ((int)flags & 0x8) == 0;
```

Condition scripts have access to most globals but **cannot** use `Input.*` or `Journal.*` (game input is blocked to prevent accidental keypresses from condition evaluations).

### Process Scripts

Used when **Processing Mode** is set to `Script`. Runs instead of an AI call. Does not return a value — it produces output by setting properties on `Result`.

```csharp
var system = Trigger?["StarSystem"]?.GetValue<string>() ?? "Unknown";
Result.Announcement = $"Arrived at {system}.";
Result.Display = $"You have jumped to {system}.";
```

Process scripts have full access to all globals including `Input.*` and `Journal.*` (when the **Allow Game Input** permission is enabled).

---

## ScriptResult

Process scripts populate the `Result` global to produce output.

| Property | Type | Description |
|---|---|---|
| `Result.Display` | `string?` | Text shown in the response panel |
| `Result.Announcement` | `string?` | Text spoken aloud via TTS |
| `Result["key"]` | `string?` | Custom named fields — serialised to JSON but not consumed by EDAI |

Both fields are optional. Leave either null to produce no display or no announcement.

---

## Global Scripts

Global scripts are user-authored C# static classes stored in the database. They can be referenced from any process or condition script using a `using static` directive.

```csharp
using static MyHelpers;

var result = FormatSystemName(Trigger?["StarSystem"]?.GetValue<string>());
Result.Announcement = result;
```

Manage global scripts in the Script Designer via the **Globals** panel. Each global is a static class with methods you define.

`GlobalScriptInjector` automatically prepends the source of each referenced global class before the script compiles. Only globals you reference are injected — unused ones are ignored.

---

## External API Globals

Three external API helper classes are available as global scripts. Enable them with `using static` directives:

```csharp
using static SpanshGlobal;
using static EdsmGlobal;
using static InaraGlobal;
```

These require the **Network** permission to be enabled (Settings → Scripting). API keys are read from [App Vars](App-Vars).

See [Scripting Globals — External APIs](Scripting-Globals#external-api-globals) for the full method list.

---

## Auto-Injected Namespaces

These namespaces are always available without any `using` directive:

- `System`
- `System.Collections.Generic`
- `System.Linq`
- `System.Text`
- `System.Text.Json`
- `System.Text.Json.Nodes`

---

## Permissions

Additional namespaces require explicit permissions in **Settings → Scripting**:

| Permission | Unlocks |
|---|---|
| **File System** | `System.IO` |
| **Network** | `System.Net.Http` |
| **Process Execution** | `System.Diagnostics` |
| **Reflection** | `System.Reflection` (with restrictions) |
| **Allow Game Input** | `Input.*` and `Journal.*` globals |

All permissions are off by default. Enable only what your scripts need.

---

## Blocked Syntax

The following are always blocked regardless of permissions. Scripts containing them are rejected at compile time:

- Reflection-based member discovery: `.GetMethod`, `.GetProperty`, `.GetField`, `.GetConstructor`, `.GetMembers`, `.InvokeMember`, `.CreateInstance`
- Type loading: `Type.GetType(...)`, `Assembly.Load/LoadFrom/LoadFile`
- `Activator.CreateInstance`, `AppDomain` access
- `dynamic` keyword
- `unsafe` blocks, `fixed` statements
- `extern` methods, `DllImport`, `LibraryImport` attributes

---

## Script Designer

The Script Designer is a dedicated window for writing and testing scripts. Open it from the event config editor or the Tools menu.

- **Left panel** — script editor with Roslyn background compilation and inline error display.
- **Center panel** — test trigger JSON input and output panel. Paste any journal event JSON and run the script against it.
- **Right sidebar** — Code Snippets library (visible when editing a process script). See [Code Snippets](Code-Snippets).

### Condition Scripts

Write and test condition scripts from the Trigger Condition Script field in the event config editor.

### Testing

Paste a sample journal event JSON into the test trigger input, then click **Run**. The script executes against real game data files and the test trigger. Output appears in the output panel.
