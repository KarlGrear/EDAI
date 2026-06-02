# Text-to-Speech (TTS)

EDAI reads AI and script responses aloud via text-to-speech. Two TTS engines are supported.

---

## TTS Engines

### SAPI (Offline)

Uses Windows built-in speech synthesis (`System.Speech.Synthesis`). Requires no API key and works without an internet connection. Voice quality depends on the voices installed on your system.

Configure in **Settings → TTS**:
- **SAPI Voice** — select any installed Windows voice.

### Edge Neural (Online)

High-quality neural voices via Microsoft Edge TTS. Requires no API key but needs an internet connection. Significantly better voice quality than SAPI.

Configure in **Settings → TTS**:
- **Language** — language/locale code (e.g. `en-US`, `en-GB`).
- **Voice** — the specific neural voice name (e.g. `en-US-AriaNeural`).
- **Rate** — speaking rate offset from neutral.
- **Pitch** — pitch offset from neutral.

### Voice Cache

Edge TTS audio is cached to disk in the `voice_cache/` directory next to the executable. Cached audio plays instantly without a network call. The cache is keyed on the phrase text, voice, language, rate, and pitch — changing any of these produces a new cache entry.

Manage the cache in **Settings → TTS → Voice Cache** (shows size, provides a clear button).

---

## Global TTS Settings

Configure the app-wide defaults in **Settings → TTS**:

| Setting | Description |
|---|---|
| **TTS Enabled** | Master switch. When off, no announcements are spoken. |
| **TTS Engine** | `SAPI` or `Edge Neural` |

---

## Per-Config Voice Override

Each event configuration can override the voice and prosody settings for its announcements.

### Voice Mode

| Mode | Behaviour |
|---|---|
| **System Default** | Use the app-wide voice configured in Settings → TTS |
| **Random** | Pick a random voice from all available voices each time |
| **Specific** | Use the named voice set in Voice Override |

### Prosody (Rate and Pitch)

Each config has independent rate and pitch controls:

| Setting | Description |
|---|---|
| **Rate Base** | Base speaking rate offset (%) from neutral. Positive = faster; negative = slower. |
| **Rate Variability** | Maximum random ± variation added to the rate base each announcement. Adds natural randomness. |
| **Pitch Base** | Base pitch offset (Hz) from neutral. Positive = higher; negative = lower. |
| **Pitch Variability** | Maximum random ± variation added to the pitch base each announcement. |

Setting variability to `0` produces consistent prosody on every announcement. A non-zero value makes repeated responses feel less robotic.

---

## Speak Title

When **Speak Title** is enabled on a config, the config's **Title** is prepended to the announcement text before it is spoken. Useful for distinguishing between multiple configs that might fire close together.

---

## Announcement Priority

Announcements are queued through the global Action Queue. Higher-priority announcements preempt lower-priority ones — if a higher-priority announcement arrives while a lower-priority one is mid-speech, the lower-priority speech is interrupted.

See [Event Configurations — Priority](Event-Configurations#priority) for priority levels.
