namespace EDAI.UI.ViewModels;

/// <summary>
/// A single AI model entry shown in the model selection dropdowns.
/// ToString() returns ModelId so that WPF editable ComboBox stores the plain model ID.
/// </summary>
public sealed record AiModelItem(string ModelId, string Provider)
{
    public string DisplayName => $"{ModelId} ({Provider})";
    public override string ToString() => ModelId;

    public static readonly IReadOnlyList<AiModelItem> All =
    [
        new("gpt-5",                        "OpenAI"),
        new("gpt-5-mini",                   "OpenAI"),
        new("gpt-5-nano",                   "OpenAI"),
        new("gpt-4o",                       "OpenAI"),
        new("gpt-4o-mini",                  "OpenAI"),
        new("gpt-4-turbo",                  "OpenAI"),
        new("gpt-4",                        "OpenAI"),
        new("gpt-3.5-turbo",               "OpenAI"),
        new("claude-opus-4-7",              "Claude"),
        new("claude-sonnet-4-6",            "Claude"),
        new("claude-haiku-4-5-20251001",    "Claude"),
        new("gemini-2.0-flash",             "Gemini"),
        new("gemini-2.0-flash-lite",        "Gemini"),
        new("gemini-1.5-pro",               "Gemini"),
        new("gemini-1.5-flash",             "Gemini"),
        new("gemini-1.5-flash-8b",          "Gemini"),
    ];
}
