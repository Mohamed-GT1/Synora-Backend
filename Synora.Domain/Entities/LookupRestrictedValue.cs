namespace Synora.Domain.Entities;

public class LookupRestrictedValue
{
    public int LookupId { get; set; }
    public string Category { get; set; } = string.Empty;
    public short Value { get; set; }
    public string Label { get; set; } = string.Empty;
}
