using CommunityToolkit.Mvvm.ComponentModel;

namespace EDAI.UI.ViewModels;

public enum VoiceOverlayState
{
    Idle,
    Listening,
    Transcribing,
    Thinking,
}

public sealed partial class VoiceOverlayViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsListening))]
    [NotifyPropertyChangedFor(nameof(IsTranscribing))]
    [NotifyPropertyChangedFor(nameof(IsThinking))]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    private VoiceOverlayState _state = VoiceOverlayState.Idle;

    [ObservableProperty] private double _overlayOpacity = 0.85;
    [ObservableProperty] private double _overlayScale   = 1.0;

    public bool IsListening     => State == VoiceOverlayState.Listening;
    public bool IsTranscribing  => State == VoiceOverlayState.Transcribing;
    public bool IsThinking      => State == VoiceOverlayState.Thinking;

    public string StatusText => State switch
    {
        VoiceOverlayState.Listening    => "Listening",
        VoiceOverlayState.Transcribing => "Transcribing",
        VoiceOverlayState.Thinking     => "Thinking",
        _                              => string.Empty,
    };

    public void SetState(VoiceOverlayState state)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() => State = state);
    }
}
