using System.Collections.Concurrent;
using System.Xml.Linq;
using EDAI.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace EDAI.Core.Input;

/// <summary>
/// Parses the active Elite Dangerous keyboard bindings from the .binds XML file.
/// Auto-discovers the file via StartPreset.start and file-watches for changes.
/// </summary>
public sealed class BindsParser : IBindsReader, IDisposable
{
    public static string DefaultBindsDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Frontier Developments", "Elite Dangerous", "Options", "Bindings");

    private readonly ILogger<BindsParser> _logger;
    private readonly string _bindsDirectory;
    private ConcurrentDictionary<string, KeyBinding> _bindings = new(StringComparer.OrdinalIgnoreCase);
    private FileSystemWatcher? _presetWatcher;
    private FileSystemWatcher? _bindsWatcher;

    public BindsParser(ILogger<BindsParser> logger)
        : this(logger, null) { }

    public BindsParser(ILogger<BindsParser> logger, string? bindsDirectory)
    {
        _logger        = logger;
        _bindsDirectory = bindsDirectory ?? DefaultBindsDirectory;
        Load();
        SetupWatchers();
    }

    public KeyBinding? this[string actionName] =>
        _bindings.TryGetValue(actionName, out var kb) ? kb : null;

    public bool HasKeyboard(string actionName) =>
        _bindings.TryGetValue(actionName, out var kb) &&
        (!string.IsNullOrEmpty(kb.PrimaryKey) || !string.IsNullOrEmpty(kb.SecondaryKey));

    public bool IsHold(string actionName) =>
        _bindings.TryGetValue(actionName, out var kb) && kb.IsHold;

    private void Load()
    {
        try
        {
            var startFile = Path.Combine(_bindsDirectory, "StartPreset.start");
            if (!File.Exists(startFile))
            {
                _logger.LogDebug("Binds StartPreset.start not found at {Path}", startFile);
                return;
            }

            var presetName = File.ReadAllText(startFile).Trim();
            if (string.IsNullOrWhiteSpace(presetName)) return;

            var bindsFile = Path.Combine(_bindsDirectory, presetName + ".binds");
            if (!File.Exists(bindsFile))
            {
                _logger.LogWarning("Binds file not found: {Path}", bindsFile);
                return;
            }

            var parsed = ParseBinds(bindsFile);
            _bindings = new ConcurrentDictionary<string, KeyBinding>(parsed, StringComparer.OrdinalIgnoreCase);
            _logger.LogDebug("Loaded {Count} keyboard bindings from preset \"{Preset}\"", parsed.Count, presetName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load binds file");
        }
    }

    private static Dictionary<string, KeyBinding> ParseBinds(string filePath)
    {
        var result = new Dictionary<string, KeyBinding>(StringComparer.OrdinalIgnoreCase);

        XDocument doc;
        try { doc = XDocument.Load(filePath); }
        catch { return result; }

        if (doc.Root == null) return result;

        foreach (var action in doc.Root.Elements())
        {
            var actionName = action.Name.LocalName;
            if (actionName is "KeyboardLayout") continue;

            var primary   = action.Element("Primary");
            var secondary = action.Element("Secondary");
            var holdEl    = action.Element("Hold");
            bool isHold   = holdEl?.Attribute("Value")?.Value == "1";

            string? primaryKey = null, primaryModifier = null;
            string? secondaryKey = null, secondaryModifier = null;

            if (primary != null)
            {
                var device = primary.Attribute("Device")?.Value;
                var key    = primary.Attribute("Key")?.Value;
                if (device == "Keyboard" && !string.IsNullOrEmpty(key) && key != "{NoDevice}" && key != "")
                {
                    primaryKey = key;
                    var mod = primary.Element("Modifier");
                    if (mod?.Attribute("Device")?.Value == "Keyboard")
                        primaryModifier = mod.Attribute("Key")?.Value;
                }
            }

            if (secondary != null)
            {
                var device = secondary.Attribute("Device")?.Value;
                var key    = secondary.Attribute("Key")?.Value;
                if (device == "Keyboard" && !string.IsNullOrEmpty(key) && key != "{NoDevice}" && key != "")
                {
                    secondaryKey = key;
                    var mod = secondary.Element("Modifier");
                    if (mod?.Attribute("Device")?.Value == "Keyboard")
                        secondaryModifier = mod.Attribute("Key")?.Value;
                }
            }

            if (primaryKey != null || secondaryKey != null)
            {
                result[actionName] = new KeyBinding
                {
                    PrimaryKey        = primaryKey,
                    PrimaryModifier   = primaryModifier,
                    SecondaryKey      = secondaryKey,
                    SecondaryModifier = secondaryModifier,
                    IsHold            = isHold,
                };
            }
        }

        return result;
    }

    private void SetupWatchers()
    {
        if (!Directory.Exists(_bindsDirectory)) return;

        try
        {
            _presetWatcher = new FileSystemWatcher(_bindsDirectory, "StartPreset.start")
            {
                NotifyFilter       = NotifyFilters.LastWrite | NotifyFilters.FileName,
                EnableRaisingEvents = true,
            };
            _presetWatcher.Changed += (_, _) => Load();
            _presetWatcher.Renamed += (_, _) => Load();

            _bindsWatcher = new FileSystemWatcher(_bindsDirectory, "*.binds")
            {
                NotifyFilter       = NotifyFilters.LastWrite,
                EnableRaisingEvents = true,
            };
            _bindsWatcher.Changed += (_, _) => Load();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set up binds file watchers");
        }
    }

    public void Dispose()
    {
        _presetWatcher?.Dispose();
        _bindsWatcher?.Dispose();
    }
}
