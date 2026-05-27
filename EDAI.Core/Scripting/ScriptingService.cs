using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using EDAI.Core.Globals;
using EDAI.Core.Interfaces;
using EDAI.Core.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Scripting;
using Microsoft.CodeAnalysis.Scripting;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Scripting;

public sealed class ScriptingService : IScriptingService
{
    private readonly ILogger<ScriptingService> _logger;

    private volatile ScriptingPermissions _permissions = new();

    public bool IsGameInputAllowed => _permissions.GameInput;
    public double WaitMultiplier   => _permissions.WaitMultiplier;
    private volatile IReadOnlyList<GlobalScriptModel> _globalScripts = [];

    // Cached delegates; Error != null means compilation failed — stored so we don't retry on every trigger.
    private readonly ConcurrentDictionary<string, Lazy<(ScriptRunner<bool>? Runner, string? Error)>> _conditionCache = new();
    private readonly ConcurrentDictionary<string, Lazy<(ScriptRunner<object?>? Runner, string? Error)>> _processCache = new();

    public ScriptingService(ILogger<ScriptingService> logger)
    {
        _logger = logger;
    }

    public void UpdatePermissions(ScriptingPermissions permissions)
    {
        _permissions = permissions;
        _conditionCache.Clear();
        _processCache.Clear();
    }

    public void UpdateGlobalScripts(IReadOnlyList<GlobalScriptModel> globals)
    {
        _globalScripts = globals;
        // Cache keys include the assembled (globals-injected) script text, so stale
        // entries are naturally orphaned — no explicit clear needed.
    }

    public IReadOnlyList<string> ValidateScript(string script)
    {
        if (string.IsNullOrWhiteSpace(script)) return [];

        // Parse in script mode so top-level statements and return are valid
        var parseOptions = CSharpParseOptions.Default.WithKind(SourceCodeKind.Script);
        var tree = CSharpSyntaxTree.ParseText(script, parseOptions);

        // Security check
        var walker = new ScriptSecurityWalker();
        walker.Visit(tree.GetRoot());
        if (walker.Violations.Count > 0)
        {
            _logger.LogWarning("Script rejected — security violations: {V}", string.Join("; ", walker.Violations));
            return walker.Violations;
        }

        // Syntax error check — catches typos and invalid statements
        var syntaxErrors = tree.GetDiagnostics()
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Select(d => $"({d.Location.GetLineSpan().StartLinePosition.Line + 1},{d.Location.GetLineSpan().StartLinePosition.Character + 1}): {d.GetMessage()}")
            .ToList();

        if (syntaxErrors.Count > 0)
            _logger.LogWarning("Script rejected — syntax errors: {E}", string.Join("; ", syntaxErrors));

        return syntaxErrors;
    }

    public async Task<(bool Passed, string? Error)> EvaluateConditionAsync(
        string script, ScriptGlobals globals, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(script)) return (true, null);

        var violations = ValidateScript(script);
        if (violations.Count > 0)
        {
            var msg = $"Security violation: {violations[0]}";
            _logger.LogWarning("Condition script rejected by security walker: {V}", string.Join("; ", violations));
            return (false, msg);
        }

        var assembled = GlobalScriptInjector.Assemble(script, _globalScripts);
        var key  = CacheKey(assembled);
        var lazy = _conditionCache.GetOrAdd(key, _ => new Lazy<(ScriptRunner<bool>?, string?)>(() =>
        {
            try
            {
                var compiled = CSharpScript.Create<bool>(assembled, BuildOptions(), typeof(ScriptGlobals));
                return (compiled.CreateDelegate(), null);
            }
            catch (CompilationErrorException ex)
            {
                var msg = $"Compilation error: {string.Join("; ", ex.Diagnostics)}";
                _logger.LogWarning("Condition script compilation failed: {E}", msg);
                return (null, msg);
            }
        }));

        var (runner, compileError) = lazy.Value;
        if (compileError != null) return (false, compileError);
        if (runner == null)       return (false, "Script could not be compiled");

        try
        {
            return (await runner(globals, ct).ConfigureAwait(false), null);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Condition script execution failed");
            return (false, $"{ex.GetType().Name}: {ex.Message}");
        }
    }

    public async Task<ScriptResult> RunProcessScriptAsync(
        string script, ScriptGlobals globals, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(script)) return globals.Result;

        var violations = ValidateScript(script);
        if (violations.Count > 0)
        {
            _logger.LogWarning("Process script rejected by security walker: {V}", string.Join("; ", violations));
            globals.Result.Error = $"Security violation: {violations[0]}";
            return globals.Result;
        }

        var assembled = GlobalScriptInjector.Assemble(script, _globalScripts);
        var key  = CacheKey(assembled);
        var lazy = _processCache.GetOrAdd(key, _ => new Lazy<(ScriptRunner<object?>?, string?)>(() =>
        {
            try
            {
                var compiled = CSharpScript.Create(assembled, BuildOptions(), typeof(ScriptGlobals));
                return (compiled.CreateDelegate(), null);
            }
            catch (CompilationErrorException ex)
            {
                var msg = $"Compilation error: {string.Join("; ", ex.Diagnostics)}";
                _logger.LogWarning("Process script compilation failed: {E}", msg);
                return (null, msg);
            }
        }));

        var (runner, compileError) = lazy.Value;
        if (compileError != null)
        {
            globals.Result.Error = compileError;
            return globals.Result;
        }

        if (runner != null)
        {
            try
            {
                await runner(globals, ct).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Process script execution failed");
                globals.Result.Error = $"{ex.GetType().Name}: {ex.Message}";
            }
        }

        return globals.Result;
    }

    public async Task<string> RunForTestAsync(
        string script, bool isProcessScript, ScriptGlobals globals,
        IReadOnlyList<GlobalScriptModel>? injectGlobals = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(script))
            return isProcessScript ? "{}" : "false";

        var violations = ValidateScript(script);
        if (violations.Count > 0)
            throw new InvalidOperationException("Security violations:\n" + string.Join("\n", violations));

        var assembled = GlobalScriptInjector.Assemble(script, injectGlobals ?? _globalScripts);
        var options   = BuildOptions();

        var consoleCapture = new StringWriter();
        var previousOut    = Console.Out;
        Console.SetOut(consoleCapture);
        try
        {
            string result;
            if (isProcessScript)
            {
                await CSharpScript.RunAsync(assembled, options, globals, typeof(ScriptGlobals), ct)
                    .ConfigureAwait(false);
                result = globals.Result.ToJson();
            }
            else
            {
                var state = await CSharpScript.RunAsync<bool>(assembled, options, globals, typeof(ScriptGlobals), ct)
                    .ConfigureAwait(false);
                result = state.ReturnValue ? "true" : "false";
            }

            var captured = consoleCapture.ToString();
            if (!string.IsNullOrEmpty(captured))
                result += "\n\n--- Console Output ---\n" + captured.TrimEnd();

            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var captured = consoleCapture.ToString();
            var error = $"{ex.GetType().Name}: {ex.Message}";
            if (!string.IsNullOrEmpty(captured))
                error += "\n\n--- Console Output (before error) ---\n" + captured.TrimEnd();
            return error;
        }
        finally
        {
            Console.SetOut(previousOut);
        }
    }

    public async Task<string> RunGlobalTestAsync(
        string classSource, string testExpression, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(classSource))
            return "No script to run.";
        if (string.IsNullOrWhiteSpace(testExpression))
            return "Enter a test expression above.";

        var violations = ValidateScript(classSource);
        if (violations.Count > 0)
            throw new InvalidOperationException("Security violations:\n" + string.Join("\n", violations));

        var options = BuildOptions();
        var globals = new ScriptGlobals(null!);
        var expr    = testExpression.TrimEnd().TrimEnd(';');

        // First try capturing the return value; if the expression is void (CS0670),
        // fall back to running it as a plain statement and rely on console output.
        var assembled = $"""
            {classSource.TrimEnd()}

            var __result = {expr};
            Result.Display = __result?.ToString() ?? "(null)";
            """;

        var consoleCapture = new StringWriter();
        var previousOut    = Console.Out;
        Console.SetOut(consoleCapture);
        try
        {
            try
            {
                await CSharpScript.RunAsync(assembled, options, globals, typeof(ScriptGlobals), ct)
                    .ConfigureAwait(false);
            }
            catch (CompilationErrorException ex) when (ex.Diagnostics.Any(d => d.Id == "CS0670"))
            {
                // Expression returns void — retry as a bare statement
                assembled = $"""
                    {classSource.TrimEnd()}

                    {expr};
                    Result.Display = "(void)";
                    """;
                await CSharpScript.RunAsync(assembled, options, globals, typeof(ScriptGlobals), ct)
                    .ConfigureAwait(false);
            }

            var output = globals.Result.Display ?? "(null)";
            var captured = consoleCapture.ToString();
            if (!string.IsNullOrEmpty(captured))
                output += "\n\n--- Console Output ---\n" + captured.TrimEnd();
            return output;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            var captured = consoleCapture.ToString();
            var error = $"{ex.GetType().Name}: {ex.Message}";
            if (!string.IsNullOrEmpty(captured))
                error += "\n\n--- Console Output (before error) ---\n" + captured.TrimEnd();
            return error;
        }
        finally
        {
            Console.SetOut(previousOut);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private ScriptOptions BuildOptions()
    {
        var p = _permissions;

        var references = new List<Assembly>
        {
            typeof(object).Assembly,              // System.Runtime
            typeof(Enumerable).Assembly,          // System.Linq
            typeof(JsonNode).Assembly,            // System.Text.Json
            typeof(StringBuilder).Assembly,       // System.Text
            typeof(ScriptResult).Assembly,        // EDAI.Core (includes Spansh, Edsm, Inara)
            typeof(HttpClient).Assembly,          // System.Net.Http (needed by API globals)
        };

        var imports = new List<string>
        {
            "System",
            "System.Collections.Generic",
            "System.Linq",
            "System.Text",
            "System.Text.Json",
            "System.Text.Json.Nodes",
            "EDAI.Core.Globals",               // Spansh, Edsm, Inara available by type name
        };

        if (p.FileSystem)        imports.Add("System.IO");
        if (p.ProcessExecution)  imports.Add("System.Diagnostics");
        if (p.Reflection)        imports.Add("System.Reflection");

        if (p.Network)
        {
            imports.Add("System.Net.Http");
            references.Add(typeof(HttpClient).Assembly);
        }

        return ScriptOptions.Default
            .WithReferences(references)
            .WithImports(imports)
            .WithOptimizationLevel(OptimizationLevel.Release)
            .WithAllowUnsafe(false);
    }

    private string CacheKey(string script)
    {
        var p   = _permissions;
        var key = $"{script}|{p.FileSystem}|{p.Network}|{p.ProcessExecution}|{p.Reflection}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
    }
}
