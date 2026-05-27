namespace EDAI.Core.Scripting;

/// <summary>
/// Controls which additional namespaces and capabilities are available to scripts.
/// All permissions are off by default — users opt in via App Settings.
/// </summary>
public sealed class ScriptingPermissions
{
    public bool FileSystem { get; set; }
    public bool Network { get; set; }
    public bool ProcessExecution { get; set; }
    public bool Reflection { get; set; }

    /// <summary>Allows scripts to send keyboard input to Elite Dangerous via Input.* and Journal.WhenNext.*</summary>
    public bool GameInput { get; set; }

    /// <summary>
    /// Multiplier applied to all Input.Wait() calls and hold durations.
    /// Slow = 1.5×, Normal = 1.0×, Fast = 0.7×.
    /// </summary>
    public double WaitMultiplier { get; set; } = 1.0;
}
