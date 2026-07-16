using ServiceTemplate.Entities.Common;
using ServiceTemplate.Entities.Utilities;

namespace ServiceTemplate.Entities;

/// <summary>
/// Placeholder domain entity demonstrating the ID, audit-field, and mapping
/// conventions. Rename or delete once the first real feature slice lands.
/// </summary>
public sealed class Example : BaseEntity, IDbEntity
{
    public string Id { get; init; } = ShortGuid.NewId(EntityPrefixes.Example);
    public required string Name { get; set; }
    public string? Description { get; set; }
}
