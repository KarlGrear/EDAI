---
allowed-tools: Read, Write, Glob, Grep, Bash(git log:*)
description: Generate a comprehensive HTML manual test plan at docs/test-plan.html. Without arguments, updates test cases while preserving existing progress. Pass "reset" to regenerate from scratch and clear all saved progress.
---

## Arguments
`$ARGUMENTS` — pass `reset` to regenerate the test plan from scratch and clear all saved progress. Omit (or leave blank) to update test cases while preserving existing progress.

## Mode
**Determine the mode from `$ARGUMENTS`:**
- If `$ARGUMENTS` is `reset` → **Reset mode**: regenerate all test cases with fresh sequential IDs starting at 1.01.
- If `$ARGUMENTS` is empty or anything else → **Update mode**: regenerate test cases but reuse existing `data-id` values where test cases match, preserving localStorage progress.

## Task
Generate a new, complete HTML manual test plan at `docs/test-plan.html`. All test cases are derived fresh from the current codebase — never copied verbatim from the old test plan. The plan must cover every manually-testable feature of the application and must NOT duplicate tests already covered by the unit test suite.

## Context
- Existing test plan **if present** (read for CSS/JS/styling structure AND existing data-id mappings): @docs/test-plan.html
- Application documentation: @CLAUDE.md
- Existing unit tests (to identify what is already covered — exclude those areas): !`git ls-files EDAI.Tests/`
- All Views: !`git ls-files EDAI.UI/Views/`
- All ViewModels: !`git ls-files EDAI.UI/ViewModels/`
- All Controls: !`git ls-files EDAI.UI/Controls/`
- Recent changes: !`git log --oneline -20`

## Instructions

### Step 0 — Determine starting point
Check whether `docs/test-plan.html` exists.

**If it does not exist:**
- Use the CSS and JS spec embedded in Step 4 below as the sole structural reference.
- Treat as Reset mode regardless of `$ARGUMENTS`.

**If it exists — Update mode:**
- Read it for: CSS variables, component classes, JS patterns, and the full list of existing `data-id` values with their step text.
- Build a lookup table: `{ "N.MM": "<step text>" }` for every `<tr data-id="N.MM">` in the file.
- Record the max numeric suffix used in each section (e.g. section 3's max might be 3.07).
- All test cases are still regenerated fresh from the codebase — but when assigning IDs (Step 4), reuse existing IDs where the new step matches.

**If it exists — Reset mode:**
- Read it for CSS variables, component classes, and JS patterns only.
- Ignore all test cases and data-ids entirely.

### Step 1 — Read source files for feature coverage
Before writing any HTML, read the following to understand what features exist:
- `EDAI.UI/MainWindow.xaml` and `MainWindow.xaml.cs`
- `EDAI.UI/Views/` — all view files
- `EDAI.UI/ViewModels/` — all viewmodel files
- `EDAI.UI/Controls/` — all custom controls
- `EDAI.Core/Pipeline/PipelineOrchestrator.cs`
- `EDAI.Core/Pipeline/OutputDispatcher.cs`
- `EDAI.Core/TTS/CompositeTtsService.cs`
- `EDAI.Core/Scripting/` — any scripting files

Also read the existing `docs/test-plan.html` to understand the CSS variables, component classes, and JS logic you must reuse verbatim.

### Step 2 — Determine what is covered by unit tests
Read the unit test files. Mark the following as out of scope for the manual plan:
- TriggerMatcher matching logic (covered by TriggerMatcherTests)
- ResponseParser JSON parsing (covered by ResponseParserTests)
- PromptBuilder assembly (covered by PromptBuilderTests)
- ActionQueue ordering/priority (covered by ActionQueueTests)
- PipelineContext state (covered by PipelineContextTests)
- JournalParser parsing (covered by JournalParserTests)
- ScriptingService compilation and execution (covered by ScriptingServiceTests)
- ScriptResult serialization (covered by ScriptResultTests)
- ScriptCommentExtractor (covered by ScriptCommentExtractorTests)

Do NOT write test cases that duplicate this logic. Manual tests should verify user-visible outcomes, not implementation details.

### Step 3 — Determine test sections
Derive the full list of test sections from the actual UI and features. Include at minimum:

**Setup**
- Fresh Install / First Launch
- Startup Sequence & Splash Screen

**Settings**
- Application Settings (API keys, model, journal path, TTS, notifications, font)
- Theme & Appearance Customization

**Event Configurations**
- Category Management
- Config List (search, filter, inline enable toggle)
- Config Edit — Trigger tab (event type, cooldown, trigger condition script)
- Config Edit — Processing tab (AI / Script / None mode, prompts, model override, aux files, session keys)
- Config Edit — Output tab (Display Title, Announce Title, TTS voice overrides, priority, tray notification)
- Config Edit — Save / Cancel / Delete / Duplicate

**Script Designer**
- Open / Close / Window state persistence
- Process script editing (AvalonEdit, syntax highlighting, Roslyn compilation errors inline)
- Trigger Condition script editing
- Code Snippets panel (visible for process scripts only, drag to editor, CRUD)
- Test Trigger JSON input (JsonTextBox: format, find/replace)
- Script test execution (real journal data, output panel)
- Expanded editor overlay (full-screen mode, two-way sync)

**Pipeline (end-to-end, manual triggers)**
- AI mode: prompt → OpenAI response → display + announce
- AI mode: Claude provider routing (model starting with "claude")
- Script mode: process script → display + announce
- None mode: no AI call, no output dispatched
- Trigger condition script (returning false suppresses pipeline)
- Cooldown enforcement
- Per-config model override takes precedence over app default
- Per-config voice override (Specific / Random / SystemDefault)
- Per-config priority (High pre-empts Low in queue)
- Aux file inclusion in AI prompt (Status, NavRoute, Market, etc.)
- Session key injection into AI prompt

**Output**
- Display panel: response card shows DisplayedOutput
- Display Title: config title shows in card even when output is empty
- Announce Title: TTS prepends config title
- TTS — SAPI (offline voice)
- TTS — Edge Neural (online, voice cache hit/miss)
- Voice cache management (clear, verify files removed)
- Tray notifications (balloon when minimised)
- Action queue ordering (multiple simultaneous triggers, priority ordering)

**Main Window**
- AI Responses tab (card display, scroll, expand/collapse)
- Session History tab (past sessions, response logs per session)
- Event Log panel (live journal events, filter by type)
- Toolbar controls (TTS mute, always-on-top, config list, theme, settings)
- Status bar (journal watcher state, error messages)

**Presets**
- Preset auto-import on startup (new config behaviour: Automatic / Prompt / Never)
- Preset update detection (LastModified comparison)
- Preset import choice dialog (when Prompt mode)
- Manual export to .edai.json

**Window Management**
- Window geometry persistence (position, size across restarts)
- Minimize to tray behaviour
- Restore from tray (single-click, double-click)
- Shift+X always exits regardless of minimize-to-tray setting
- Always on Top toggle

**Error Handling**
- No API key configured (modal on first call, status bar only on repeat)
- Invalid journal path (modal on startup)
- AI call failure (network error, invalid key)
- Script compilation error display
- Script runtime exception display

Add additional sections for any features found in the source that are not listed above.

### Step 4 — Write the HTML file

Write `docs/test-plan.html` as a single self-contained file. Reuse the exact CSS variables and component structure from the existing plan:

```css
:root {
  --bg: #121212; --surface: #1e1e1e; --surface2: #2a2a2a;
  --accent: #FF6D00; --accent2: #ff9a3c; --text: #e0e0e0;
  --muted: #888; --pass: #4caf50; --fail: #f44336; --skip: #9e9e9e;
  --warn: #ff9800; --border: #333;
}
```

**Assigning `data-id` values:**

- **Reset mode**: assign IDs sequentially from scratch: `1.01`, `1.02`, … `2.01`, `2.02`, etc.
- **Update mode**: for each generated test case, look up its step text in the existing data-id lookup table (built in Step 0). If a close match exists in the same section, reuse that ID. If no match exists, assign a new ID: `N.MM` where `MM` = (max existing suffix in that section) + 1. This ensures localStorage-keyed progress carries forward for unchanged tests.

**Required structural elements** (copy from existing plan):
- `<header>` with title and subtitle — sticky, orange background
- `.layout` flexbox with `<nav>` sidebar (240px, sticky) and `<main>` content area
- `<nav>` with `.section` anchors for each group and `<a href="#sN">` links per section
- `<h2 id="sN">` section headers with `.num` badge
- `.precondition` div where needed
- `<table>` per section with columns: `#` | `Step` | `Expected Result` | `Notes` | `Result`
- `<select class="result-select">` with Pass / Fail / Skip options in every Result cell
- `<input class="notes">` in every Notes cell
- `.summary-bar` fixed at bottom showing Pass / Fail / Skip / Total counts
- `<style>` and `<script>` tags inline — no external dependencies

**JavaScript requirements:**

```javascript
// Auto-save results to localStorage on every change
function tally() {
  let pass = 0, fail = 0, skip = 0;
  document.querySelectorAll('select.result-select').forEach(s => {
    if (s.value === 'pass') pass++;
    else if (s.value === 'fail') fail++;
    else if (s.value === 'skip') skip++;
  });
  const total = document.querySelectorAll('select.result-select').length;
  document.getElementById('s-pass').textContent = pass;
  document.getElementById('s-fail').textContent = fail;
  document.getElementById('s-skip').textContent = skip;
  document.getElementById('s-total').textContent = total;
  saveToLocalStorage();
}

function saveToLocalStorage() {
  const data = {};
  document.querySelectorAll('tr[data-id]').forEach(row => {
    const id = row.dataset.id;
    const result = row.querySelector('select.result-select').value;
    const notes = row.querySelector('input.notes').value;
    data[id] = { result, notes };
  });
  localStorage.setItem('edai-test-plan', JSON.stringify(data));
}

function loadFromLocalStorage() {
  const raw = localStorage.getItem('edai-test-plan');
  if (!raw) return;
  const data = JSON.parse(raw);
  document.querySelectorAll('tr[data-id]').forEach(row => {
    const d = data[row.dataset.id];
    if (!d) return;
    row.querySelector('select.result-select').value = d.result || '';
    row.querySelector('input.notes').value = d.notes || '';
  });
  tally();
}

function exportResults() {
  const raw = localStorage.getItem('edai-test-plan') || '{}';
  const results = JSON.parse(raw);
  const pass = Object.values(results).filter(r => r.result === 'pass').length;
  const fail = Object.values(results).filter(r => r.result === 'fail').length;
  const skip = Object.values(results).filter(r => r.result === 'skip').length;
  const total = document.querySelectorAll('select.result-select').length;
  const payload = {
    generated: document.querySelector('header p').textContent,
    exported: new Date().toISOString(),
    summary: { pass, fail, skip, pending: total - pass - fail - skip, total },
    results
  };
  const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' });
  const a = document.createElement('a');
  a.href = URL.createObjectURL(blob);
  a.download = 'test-plan-results.json';
  a.click();
}

function importResults(event) {
  const file = event.target.files[0];
  if (!file) return;
  const reader = new FileReader();
  reader.onload = e => {
    try {
      const payload = JSON.parse(e.target.result);
      const data = payload.results || payload;
      localStorage.setItem('edai-test-plan', JSON.stringify(data));
      loadFromLocalStorage();
    } catch(ex) { alert('Invalid results file: ' + ex.message); }
  };
  reader.readAsText(file);
}

// Add notes change listener
document.querySelectorAll('input.notes').forEach(n => n.addEventListener('input', saveToLocalStorage));

window.addEventListener('load', () => { loadFromLocalStorage(); tally(); });
```

**Each `<tr>` must have `data-id="N.NN"`** so localStorage keying works. Example:
```html
<tr data-id="1.01">
  <td>1.01</td>
  <td class="step">Launch EDAI with no EDAI.db present.</td>
  <td class="expect">EDAI.db is created. All migrations applied. No error dialog.</td>
  <td><input class="notes" /></td>
  <td class="result">
    <select class="result-select" onchange="tally()">
      <option value="">—</option>
      <option value="pass">Pass</option>
      <option value="fail">Fail</option>
      <option value="skip">Skip</option>
    </select>
  </td>
</tr>
```

**Add Export/Import controls** to the header area (right side of the sticky header):
```html
<div style="display:flex;gap:8px;align-items:center;margin-top:8px">
  <button onclick="exportResults()" style="...orange button style...">Export Results JSON</button>
  <label style="...muted button style...">Import Results
    <input type="file" accept=".json" onchange="importResults(event)" style="display:none">
  </label>
  <button onclick="if(confirm('Clear all results?')){localStorage.removeItem('edai-test-plan');location.reload()}"
    style="...muted button style...">Clear All</button>
</div>
```

### Step 5 — Quality checks before writing
Before writing the file:
- Every feature in CLAUDE.md must have at least one test case
- Every section in the nav must have a corresponding `<h2 id="sN">`
- No test case should test logic already covered by unit tests
- Every table row must have `data-id` set to its test ID
- The summary bar IDs (`s-pass`, `s-fail`, `s-skip`, `s-total`) must be present
- Test IDs must be unique; in Update mode, previously-used IDs are reused for matching steps and new IDs extend beyond the old max

Write the complete HTML file to `docs/test-plan.html`. The file should be comprehensive — aim for 150+ test cases covering all manual-testable features.
