using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AnheloPets.API.Models;

/// <summary>
/// Una fila por acción auditada. La escribe automáticamente AuditSaveChangesInterceptor
/// (cambios hechos con EF) y UserService (inicios de sesión).
/// </summary>
[Table("audit_logs")]
public class AuditLog
{
    [Key]
    [Column("audit_log_id")]
    public long AuditLogId { get; set; }

    [Column("occurred_at")]
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    /// <summary>user_id del token; null si la acción fue anónima (registro, login fallido).</summary>
    [Column("user_id")]
    public string? UserId { get; set; }

    [Column("username")]
    [MaxLength(100)]
    public string Username { get; set; } = "public";

    [Column("user_roles")]
    [MaxLength(200)]
    public string? UserRoles { get; set; }

    /// <summary>Mascotas, Adopciones, Rescates, Salud, Usuarios, Donaciones, Voluntarios, Casas cuna, Autenticación.</summary>
    [Column("module")]
    [MaxLength(50)]
    public string Module { get; set; } = "General";

    /// <summary>crear, editar, eliminar, aprobar, rechazar, estado, password, login.</summary>
    [Column("action_type")]
    [MaxLength(20)]
    public string ActionType { get; set; } = "editar";

    /// <summary>Texto legible, p. ej. "Editó Mascota".</summary>
    [Column("action")]
    [MaxLength(200)]
    public string Action { get; set; } = string.Empty;

    [Column("entity")]
    [MaxLength(100)]
    public string? Entity { get; set; }

    [Column("entity_id")]
    public string? EntityId { get; set; }

    /// <summary>Nombre legible del elemento afectado ("Luna", "María Pérez").</summary>
    [Column("entity_label")]
    [MaxLength(200)]
    public string? EntityLabel { get; set; }

    [Column("description")]
    public string? Description { get; set; }

    [Column("old_values", TypeName = "jsonb")]
    public string? OldValues { get; set; }

    [Column("new_values", TypeName = "jsonb")]
    public string? NewValues { get; set; }

    [Column("success")]
    public bool Success { get; set; } = true;
}
