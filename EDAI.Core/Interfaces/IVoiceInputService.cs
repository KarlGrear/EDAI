using EDAI.Core.Models;

namespace EDAI.Core.Interfaces;

public interface IVoiceInputService
{
    /// <summary>Raised when the voice pipeline state changes (Idle/Listening/Transcribing/Thinking).</summary>
    event EventHandler<VoiceInputStateChangedEventArgs>? StateChanged;

    /// <summary>Starts listening for the configured hotkey and enables the voice pipeline.</summary>
    void Start();

    /// <summary>Stops the hotkey listener and terminates any active recording.</summary>
    void Stop();
}

public sealed class VoiceInputStateChangedEventArgs : EventArgs
{
    public required VoiceInputState State { get; init; }
}
