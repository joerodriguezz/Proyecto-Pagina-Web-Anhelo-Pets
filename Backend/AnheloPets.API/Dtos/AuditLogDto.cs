namespace AnheloPets.API.DTOs;

public class AuditLogDto
{
    public long AuditLogId { get; set; }
    public DateTime OccurredAt { get; set; }
    public string? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? UserRoles { get; set; }
    public string Module { get; set; } = string.Empty;
    public string ActionType { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Entity { get; set; }
    public string? EntityId { get; set; }
    public string? EntityLabel { get; set; }
    public string? Description { get; set; }
    /// <summary>JSON crudo (objeto campo → valor).</summary>
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public bool Success { get; set; }
}
