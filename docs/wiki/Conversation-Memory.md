# Conversation Memory

EDAI maintains a rolling conversation history for the voice AI fallback path. When you speak a phrase that doesn't match any voice trigger pattern, a free-form AI call is made — and that exchange is remembered for the duration of the session.

---

## How It Works

1. You activate voice input (hotkey) and speak a phrase.
2. EDAI checks your enabled voice trigger configs. If none match, it falls back to a conversational AI call.
3. The transcribed phrase is sent to the AI along with the last N turns of conversation history.
4. The AI response is spoken aloud and both the user turn and assistant turn are saved to the history.

On the next voice exchange, the history is prepended to the prompt again — giving the AI context from recent conversation.

---

## Settings

Configure in **Settings → Voice**:

| Setting | Description |
|---|---|
| **Conversation History Max Turns** | Maximum number of turns (user + assistant each count as one) to include in the history window. Default: 20. |
| **Conversation History Max Age (hours)** | Turns older than this are excluded. Default: 2. |

Reducing max turns lowers token usage at the cost of shorter memory. Reducing max age ensures stale context from an earlier session doesn't bleed into a new one.

---

## Forgetting History

Click the **Forget Conversation Memory** button (brain icon) in the main toolbar to wipe the entire history immediately. Useful when switching activities or starting a new play session.

History is also naturally pruned: entries older than **Max Age Hours** are excluded from the window and cleaned up automatically after each voice exchange.

---

## Scope

Conversation memory only applies to the **voice AI fallback path** — the free-form conversational exchanges when no trigger config matches. Voice-triggered pipeline runs (where a config fires via pattern match) are **not** stored in conversation memory.
