namespace EDAI.Data.Entities;

public sealed class AppVarEntity
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string? ValueEncrypted { get; set; }    // DPAPI-encrypted when IsSecret; plaintext when not
    public string? Description { get; set; }
    public bool IsSecret { get; set; }
    public bool IsSystem { get; set; }
}
