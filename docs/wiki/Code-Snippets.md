# Code Snippets

The Code Snippets library is a persistent, categorised collection of reusable script fragments available in the Script Designer. Snippets speed up script authoring by providing ready-made patterns for common tasks.

---

## Accessing Snippets

Open the **Script Designer** (from the event config editor or Tools menu) while editing a **process script**. The snippet panel appears as the right sidebar when the Script Designer is in process script mode.

The panel is hidden when editing a condition script.

---

## Using a Snippet

- **Browse** — expand a category to see its snippets.
- **Click a snippet** to preview its code in the small inline editor.
- **Drag a snippet** onto the main script editor to insert it at the cursor position.

---

## Categories

Snippets are organised into categories. Built-in categories:

| Category | Contents |
|---|---|
| **Session** | Reading and writing `session.json` values |
| **Trigger** | Accessing fields from the triggering event |
| **Status** | Reading ship state flags from `Status.json` |
| **NavRoute** | Reading the current plotted route |
| **Market** | Accessing commodity prices |
| **Game Files** | Outfitting, Shipyard, ShipLocker, ModulesInfo |
| **Formatting** | String formatting helpers |
| **Game Input** | Key press, hold, binding press, clipboard, journal await |
| **Spansh** | All SpanshGlobal API methods |
| **EDSM** | All EdsmGlobal API methods |
| **Inara** | All InaraGlobal API methods |

---

## Adding Custom Snippets

1. In the snippet panel, click **Manage Snippets** (gear icon).
2. Click **Add Snippet**.
3. Give it a name and paste or type the code.
4. Assign it to a category (select an existing separator/category or type a new one).
5. Click **Save**.

Custom snippets behave identically to built-in ones.

---

## Separators

Separators are the category headers in the snippet list. They group related snippets and can be collapsed to reduce visual noise. The count of child snippets is shown when a separator is collapsed (e.g. `Session (8)`).

Drag a separator to reorder it (along with all its child snippets) in the list.

---

## Expanded Editor

Clicking inside the small code preview in the snippet panel opens a full-screen editor overlay within the Script Designer window. This lets you read or edit the snippet code comfortably before dragging it to your script.

Changes made in the expanded editor are synced back to the snippet panel in real time.
