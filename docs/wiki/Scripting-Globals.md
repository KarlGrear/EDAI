# Scripting Globals

All variables and methods available inside EDAI scripts. Globals are injected automatically — no declaration needed.

---

## Data Globals

Available in both condition scripts and process scripts.

| Variable | Type | Description |
|---|---|---|
| `Trigger` | `JsonNode?` | The journal event that fired this pipeline run |
| `Status` | `JsonNode?` | Contents of `Status.json` — current ship state and flags |
| `NavRoute` | `JsonNode?` | Contents of `NavRoute.json` — current plotted route |
| `Market` | `JsonNode?` | Contents of `Market.json` — station commodity prices |
| `Outfitting` | `JsonNode?` | Contents of `Outfitting.json` — available modules at station |
| `Shipyard` | `JsonNode?` | Contents of `Shipyard.json` — available ships at station |
| `ShipLocker` | `JsonNode?` | Contents of `ShipLocker.json` — on-foot inventory |
| `ModulesInfo` | `JsonNode?` | Contents of `ModulesInfo.json` — installed modules on current ship |
| `EventHistory` | `JsonArray` | Chronological snapshot of recent journal events (oldest first, newest last); capped at 500 |
| `AppVars` | `IReadOnlyDictionary<string, string?>` | All App Var key-value pairs; secrets are pre-decrypted |

**Null safety:** All aux file globals (`Status`, `NavRoute`, etc.) are `null` when the file doesn't exist on disk. Always null-check before accessing.

---

## Session Global

| Variable | Type | Description |
|---|---|---|
| `Session` | `JsonNode?` | Contents of `session.json`. Unlike other globals, **re-reads the file on every property access** so concurrent script writes are immediately visible. Null when `session.json` doesn't exist yet. |

### Session Write Methods

Available in all scripts.

| Method | Description |
|---|---|
| `SetSession(string key, JsonNode? value)` | Set a session key. Pass `null` to remove the key. |
| `DeleteSession(string key)` | Remove a key if present. |
| `ClearSession()` | Remove all session keys. |

---

## Binds Global

| Variable | Type | Description |
|---|---|---|
| `Binds` | `IBindsReader` | Elite Dangerous keybindings loaded from the active preset. |

### IBindsReader Members

| Member | Description |
|---|---|
| `Binds["ActionName"]` | Returns `KeyBinding?` for the named action, or `null` if not bound |
| `Binds.HasKeyboard("ActionName")` | Returns `true` if the action has a keyboard binding |
| `Binds.IsHold("ActionName")` | Returns `true` if the action is a hold-type binding |

`KeyBinding` has properties: `PrimaryKey`, `PrimaryModifier`, `SecondaryKey`, `SecondaryModifier`, `IsHold`.

---

## Input Global

**Process scripts only.** Requires **Allow Game Input** permission (Settings → Scripting).

| Method | Description |
|---|---|
| `Input.Press(key)` | Tap a key by name. Returns `bool` — `false` if the key name is unknown. |
| `Input.Hold(key, ms)` | Hold a key for the specified number of milliseconds. |
| `Input.KeyDown(key)` | Send key-down only. |
| `Input.KeyUp(key)` | Send key-up only. |
| `Input.Wait(ms)` | Delay, scaled by the **Input Timing** setting. |
| `Input.PressBinding(action)` | Press the primary keyboard binding for a named Elite Dangerous action. |
| `Input.HoldBinding(action, ms)` | Hold the primary keyboard binding for the specified duration. |
| `Input.GetClipboard()` | Read current clipboard text. No permission required; available in all scripts. |
| `Input.SetClipboard(text)` | Write text to the clipboard. Requires Allow Game Input + process script. |
| `Input.Paste()` | Send Ctrl+V. |

Key names follow the Elite Dangerous binding format (e.g. `"Key_Space"`, `"Key_F1"`, `"Key_LeftArrow"`).

**Important:** Always call `Journal.WhenNext(...)` **before** pressing the key that triggers the journal event — register the waiter first, then press.

---

## Journal Global

**Process scripts only.** Requires **Allow Game Input** permission.

| Method | Description |
|---|---|
| `await Journal.WhenNext(eventType, timeoutMs)` | Returns `Task<JsonNode?>` completing when the next matching journal event fires, or `null` on timeout. |
| `await Journal.WhenNextAny(eventTypes[], timeoutMs)` | Returns `Task<JsonNode?>` completing on the first event matching any of the given types, or `null` on timeout. |

Example — press a key and wait for the confirmation event:

```csharp
var waiter = Journal.WhenNext("HeatWarning", 5000);
Input.PressBinding("Boost");
var evt = await waiter;
Result.Announcement = evt != null ? "Heat warning detected." : "No heat warning.";
```

---

## Result Global

**Process scripts only.**

| Property | Description |
|---|---|
| `Result.Display` | Text shown in the response panel |
| `Result.Announcement` | Text spoken aloud via TTS |
| `Result["key"]` | Custom named fields — included in JSON output but not displayed or spoken |

---

## External API Globals

Opt-in via `using static` directives. Requires **Network** permission (Settings → Scripting). API keys are read from [App Vars](App-Vars).

### SpanshGlobal

```csharp
using static SpanshGlobal;
```

All methods return `Task<JsonNode?>`. Returns `null` on error.

| Method | Description |
|---|---|
| `AutocompleteSystem(name)` | System name autocomplete |
| `NearestPopulated(x, y, z)` | Nearest populated system to coordinates |
| `NeutronRoute(from, to)` | Neutron highway route |
| `RoadToRiches(from, maxDist, minValue)` | Road to riches scanning route |
| `ExobiologyRoute(from, maxDist)` | Exobiology route |
| `FleetCarrierRoute(from, to, fuelCapacity)` | Fleet carrier jump route |
| `TouristRoute(from, systems[])` | Tourist beacon route |
| `AmmoniaRoute(from, maxDist)` | Ammonia world route |
| `GenericStarsRoute(from, to, starTypes[])` | Route filtered by star type |
| `SearchSystems(query)` | Search systems by name or criteria |
| `SearchBodies(query)` | Search bodies by name or criteria |
| `SearchStations(query)` | Search stations by name or criteria |

### EdsmGlobal

```csharp
using static EdsmGlobal;
```

All methods return `Task<JsonNode?>`. Returns `null` on error.

| Method | Description |
|---|---|
| `GetSystem(name)` | System information |
| `GetSphereSystems(name, radius)` | Systems within a sphere |
| `GetCubeSystems(name, size)` | Systems within a cube |
| `GetBodies(name)` | Bodies in a system |
| `GetEstimatedValue(name)` | Estimated system value |
| `GetStations(name)` | Stations in a system |
| `GetFactions(name)` | Factions in a system |
| `GetTraffic(name)` | Traffic statistics |
| `GetDeaths(name)` | Death statistics |
| `GetCommanderPosition(commanderName)` | Commander's last known position |
| `GetCommanderCredits(commanderName)` | Commander's credit history |
| `GetPositionFromLogs()` | Commander position from flight logs (uses `EDSM_COMMANDER_NAME` App Var) |

### InaraGlobal

```csharp
using static InaraGlobal;
```

All methods return `Task<JsonNode?>`. Returns `null` on error.

| Method | Description |
|---|---|
| `getCommanderProfile(name)` | Commander profile |
| `getCommanderSquadron(name)` | Commander's squadron |
| `getCommanderFleetCarrier(name)` | Commander's fleet carrier |
| `getCommunityGoals()` | Active community goals |
| `getStationMarket(stationName, systemName)` | Station commodity market |
| `getStationShipyard(stationName, systemName)` | Station shipyard |
| `getStationOutfitting(stationName, systemName)` | Station outfitting |
| `getSystems(names[])` | Bulk system lookup |
