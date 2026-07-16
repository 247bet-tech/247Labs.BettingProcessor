using Labs247.AuditLog.Auditing;

namespace ServiceTemplate.Entities;

/// <summary>
/// Common audit fields inherited by all domain entities.
/// </summary>
public abstract class BaseEntity : AuditLogBase
{
    public bool IsActive { get; set; } = true;
    public bool IsDeleted { get; set; } = false;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
}
