namespace EDAI.Core.Models;

/// <summary>
/// Root wrapper for a shareable global-script export file.
/// <see cref="EdaiExportType"/> acts as a type discriminator so imports can
/// reject unrelated EDAI export files with a clear error message.
/// </summary>
public sealed class GlobalScriptExportDocument
{
    public string EdaiExportVersion { get; init; } = "1.0";
    public string EdaiExportType    { get; init; } = "GlobalScript";
    public DateTime ExportedAt      { get; init; } = DateTime.UtcNow;
    public GlobalScriptExportPayload Script { get; init; } = new();
}

/// <summary>
/// All shareable fields from <see cref="GlobalScriptModel"/>.
/// Database-specific fields (Id, CreatedAt, UpdatedAt) are excluded.
/// <see cref="Name"/> is the stable cross-system identity.
/// <see cref="LastModified"/> is used for import version comparison.
/// </summary>
public sealed class GlobalScriptExportPayload
{
    public string Name         { get; init; } = string.Empty;
    public string Source       { get; init; } = string.Empty;
    public bool   IsEnabled    { get; init; } = true;
    public DateTime LastModified { get; init; }
}
