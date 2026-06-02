# AI Providers

EDAI supports three AI providers: OpenAI, Anthropic Claude, and Google Gemini. Only the providers you configure with API keys are usable.

---

## API Keys

Set API keys in **Settings → AI**. Keys are encrypted with Windows DPAPI and never stored in plain text.

| Setting | Provider |
|---|---|
| **OpenAI API Key** | OpenAI (GPT models) |
| **Claude API Key** | Anthropic Claude |
| **Gemini API Key** | Google Gemini |

---

## Default Model

The **Default Model** in Settings → AI applies to all event configurations that do not have a **Model Override** set. Set it to any model string from your chosen provider.

Common examples:

| Provider | Example models |
|---|---|
| OpenAI | `gpt-4o`, `gpt-4o-mini`, `o4-mini` |
| Claude | `claude-opus-4-7`, `claude-sonnet-4-6`, `claude-haiku-4-5-20251001` |
| Gemini | `gemini-2.0-flash`, `gemini-2.5-pro` |

---

## Provider Routing

The provider is determined by the model string (case-insensitive prefix match):

| Model prefix | Routes to |
|---|---|
| `claude-` | Anthropic Claude |
| `gemini-` | Google Gemini |
| anything else | OpenAI |

This applies to both the Default Model and any per-config Model Override.

---

## Model Override

Each event configuration can override the default model. Set the **Model Override** field on the config to any model string. Leave blank to use the app default.

Per-config overrides are useful when:
- One config needs a more capable (slower/more expensive) model for complex analysis.
- Another config needs a faster/cheaper model for quick responses.
- You want to use a different provider for specific events.

---

## System Persona

The **System Persona** in Settings → AI is the system prompt sent to the AI before every user message. Use it to define how the AI should behave — its personality, tone, role, and any standing instructions.

Example:
```
You are ARIA, an AI navigation and tactical officer aboard an Elite Dangerous vessel.
Respond concisely and in character. Use nautical/space terminology.
Keep Display text under 200 words and Announcement text under 50 words.
```

---

## Prompt Structure

When **Processing Mode** is `AI`, the full message sent to the provider is assembled in this order:

1. **System Persona** (from Settings → AI)
2. **Config Prompt** — the text you wrote in the Prompt field
3. **Triggering Event JSON** — the raw journal event that fired the config
4. **Auxiliary files** — any enabled context files (Status, NavRoute, Market, etc.)
5. **Session Variables** — any included session variable key-value pairs
6. **Schema Instruction** — instructs the model to respond with `{"Display": "...", "Announcement": "..."}`

The AI must respond in the schema format. EDAI parses `Display` and `Announcement` from the response. Any other fields in the response are ignored.

---

## Response Format

All AI responses are expected in this JSON format:

```json
{
  "Display": "Text shown in the response panel.",
  "Announcement": "Text spoken aloud."
}
```

- Either field can be empty or omitted.
- If the AI returns text that is not valid JSON, the response is discarded.

---

## Conversation History (Voice Fallback)

When voice input is used and no voice trigger patterns match, a conversational AI call is made. This call uses the voice AI model and system persona from **Settings → Voice**, and prepends recent conversation history from [Conversation Memory](Conversation-Memory).
