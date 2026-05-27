using EDAI.UI.ViewModels;

namespace EDAI.Tests.UI.ViewModels;

public sealed class NotificationItemViewModelTests
{
    [Fact]
    public void HasBody_WhenBodyIsNull_ReturnsFalse()
    {
        var vm = new NotificationItemViewModel("Title", null, AnnouncementPriority.Low, 60_000);
        try { Assert.False(vm.HasBody); }
        finally { vm.Dispose(); }
    }

    [Fact]
    public void HasBody_WhenBodyIsEmpty_ReturnsFalse()
    {
        var vm = new NotificationItemViewModel("Title", "", AnnouncementPriority.Low, 60_000);
        try { Assert.False(vm.HasBody); }
        finally { vm.Dispose(); }
    }

    [Fact]
    public void HasBody_WhenBodyIsNonEmpty_ReturnsTrue()
    {
        var vm = new NotificationItemViewModel("Title", "Some text", AnnouncementPriority.Low, 60_000);
        try { Assert.True(vm.HasBody); }
        finally { vm.Dispose(); }
    }

    [Fact]
    public void Constructor_SetsPropertiesCorrectly()
    {
        var vm = new NotificationItemViewModel("Jump detected", "Arrived at Alpha Centauri", AnnouncementPriority.High, 60_000);
        try
        {
            Assert.Equal("Jump detected", vm.Title);
            Assert.Equal("Arrived at Alpha Centauri", vm.Body);
            Assert.Equal(AnnouncementPriority.High, vm.Priority);
        }
        finally { vm.Dispose(); }
    }

    [Fact]
    public void DismissCommand_RaisesDismissRequestedEvent()
    {
        var vm = new NotificationItemViewModel("Title", null, AnnouncementPriority.Low, 60_000);
        NotificationItemViewModel? raised = null;
        vm.DismissRequested += v => raised = v;
        try
        {
            vm.DismissCommand.Execute(null);
            Assert.Same(vm, raised);
        }
        finally { vm.Dispose(); }
    }

    [Fact]
    public async Task Timer_WhenElapsed_FiresDismissRequested()
    {
        var vm = new NotificationItemViewModel("Title", null, AnnouncementPriority.Low, displayMs: 50);
        var tcs = new TaskCompletionSource<NotificationItemViewModel>();
        vm.DismissRequested += v => tcs.TrySetResult(v);
        try
        {
            var completed = await Task.WhenAny(tcs.Task, Task.Delay(2_000)) == tcs.Task;
            Assert.True(completed, "DismissRequested was not raised within 2 seconds");
            Assert.Same(vm, await tcs.Task);
        }
        finally { vm.Dispose(); }
    }
}
