using EDAI.UI.ViewModels;

namespace EDAI.Tests.UI.ViewModels;

public sealed class VoiceOverlayViewModelTests
{
    [Fact]
    public void DefaultState_IsIdle_AllFlagsAndTextAreEmpty()
    {
        var vm = new VoiceOverlayViewModel();

        Assert.Equal(VoiceOverlayState.Idle, vm.State);
        Assert.False(vm.IsListening);
        Assert.False(vm.IsTranscribing);
        Assert.False(vm.IsThinking);
        Assert.Equal(string.Empty, vm.StatusText);
    }

    [Fact]
    public void State_Listening_SetsCorrectFlagsAndText()
    {
        var vm = new VoiceOverlayViewModel();

        vm.State = VoiceOverlayState.Listening;

        Assert.True(vm.IsListening);
        Assert.False(vm.IsTranscribing);
        Assert.False(vm.IsThinking);
        Assert.Equal("Listening", vm.StatusText);
    }

    [Fact]
    public void State_Transcribing_SetsCorrectFlagsAndText()
    {
        var vm = new VoiceOverlayViewModel();

        vm.State = VoiceOverlayState.Transcribing;

        Assert.False(vm.IsListening);
        Assert.True(vm.IsTranscribing);
        Assert.False(vm.IsThinking);
        Assert.Equal("Transcribing", vm.StatusText);
    }

    [Fact]
    public void State_Thinking_SetsCorrectFlagsAndText()
    {
        var vm = new VoiceOverlayViewModel();

        vm.State = VoiceOverlayState.Thinking;

        Assert.False(vm.IsListening);
        Assert.False(vm.IsTranscribing);
        Assert.True(vm.IsThinking);
        Assert.Equal("Thinking", vm.StatusText);
    }

    [Fact]
    public void State_TransitionFromListeningToIdle_ClearsFlags()
    {
        var vm = new VoiceOverlayViewModel();
        vm.State = VoiceOverlayState.Listening;

        vm.State = VoiceOverlayState.Idle;

        Assert.False(vm.IsListening);
        Assert.False(vm.IsTranscribing);
        Assert.False(vm.IsThinking);
        Assert.Equal(string.Empty, vm.StatusText);
    }

    [Fact]
    public void State_EachStateHasExactlyOneActiveFlag()
    {
        var vm = new VoiceOverlayViewModel();
        var states = new[]
        {
            VoiceOverlayState.Listening,
            VoiceOverlayState.Transcribing,
            VoiceOverlayState.Thinking,
        };

        foreach (var state in states)
        {
            vm.State = state;
            var activeCount = (vm.IsListening ? 1 : 0) + (vm.IsTranscribing ? 1 : 0) + (vm.IsThinking ? 1 : 0);
            Assert.Equal(1, activeCount);
        }
    }
}
