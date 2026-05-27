using EDAI.Core.Models;
using EDAI.Core.Scripting;

namespace EDAI.Core.Interfaces;

public interface IScriptingService
{
    /// <summary>Static syntax + security check. Returns violation messages; empty means safe to compile.</summary>
    IReadOnlyList<string> ValidateScript(string script);

    /// <summary>
    /// Compiles and runs a condition script.
    /// Returns (true, null) if the condition passes, (false, null) if it returns false,
    /// or (false, errorMessage) if the script throws at runtime or fails to compile.
    /// </summary>
    Task<(bool Passed, string? Error)> EvaluateConditionAsync(string script, ScriptGlobals globals, CancellationToken ct = default);

    /// <summary>Compiles and runs a process script. Returns the populated ScriptResult.</summary>
    Task<ScriptResult> RunProcessScriptAsync(string script, ScriptGlobals globals, CancellationToken ct = default);

    /// <summary>Replaces active permissions and clears the compiled-script cache.</summary>
    void UpdatePermissions(ScriptingPermissions permissions);

    /// <summary>Replaces the active set of enabled global scripts used for injection.</summary>
    void UpdateGlobalScripts(IReadOnlyList<GlobalScriptModel> globals);

    /// <summary>Returns true when the Allow Game Input permission is currently set.</summary>
    bool IsGameInputAllowed { get; }

    /// <summary>Returns the current wait multiplier for Input.Wait() calls (1.0 = Normal).</summary>
    double WaitMultiplier { get; }

    /// <summary>
    /// Compiles and runs a script for the designer test runner.
    /// Returns the result JSON (process) or "true"/"false" (condition).
    /// When <paramref name="injectGlobals"/> is provided it overrides the service's internal
    /// enabled-globals list so the test can use all globals regardless of enabled status.
    /// </summary>
    Task<string> RunForTestAsync(string script, bool isProcessScript, ScriptGlobals globals,
        IReadOnlyList<GlobalScriptModel>? injectGlobals = null, CancellationToken ct = default);

    /// <summary>
    /// Compiles the global class source and evaluates testExpression in that context.
    /// Returns the string representation of the expression result, or any error message.
    /// testExpression should be a C# expression, e.g. "FormatHelpers.FormatDistance(42.5)".
    /// </summary>
    Task<string> RunGlobalTestAsync(string classSource, string testExpression, CancellationToken ct = default);
}
