using System.Security.Claims;
using System.Text.Json;
using AnheloPets.API.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AnheloPets.API.Data;

/// <summary>
/// Registra en audit_logs cada creación, edición y borrado que pasa por EF Core,
/// con el usuario real del token. Así la auditoría no depende de que cada pantalla
/// del frontend se acuerde de registrar la acción, y nadie la puede alterar desde
/// el navegador.
///
/// Si la tabla audit_logs todavía no existe (migración sin aplicar) o la escritura
/// falla, la operación principal NO se ve afectada: se usa un savepoint dentro de las
/// transacciones explícitas y el error solo se registra en el log del servidor.
/// </summary>
public class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    // Campos que no se guardan nunca en la auditoría (ni su valor ni como "cambio").
    private static readonly HashSet<string> IgnoredProperties = new(StringComparer.Ordinal)
    {
        "PasswordHash", "CreatedAt", "CreatedBy", "ModifiedAt", "ModifiedBy",
    };

    // Campos cuyo cambio, por sí solo, es un "cambio de estado" y no una edición general.
    private static readonly HashSet<string> StatusProperties = new(StringComparer.Ordinal)
    {
        "AnimalStatus", "Status", "Active", "IsPrimary", "EndDate",
    };

    private static readonly Dictionary<Type, (string Module, string Label)> EntityInfo = new()
    {
        [typeof(Animal)] = ("Mascotas", "Mascota"),
        [typeof(AnimalPhoto)] = ("Mascotas", "Foto de mascota"),
        [typeof(AdoptionRequest)] = ("Adopciones", "Solicitud de adopción"),
        [typeof(RescueRecord)] = ("Rescates", "Rescate"),
        [typeof(AnimalMedicalRecord)] = ("Salud", "Expediente médico"),
        [typeof(Veterinarian)] = ("Salud", "Veterinario"),
        [typeof(User)] = ("Usuarios", "Usuario"),
        [typeof(UserProfile)] = ("Usuarios", "Perfil de usuario"),
        [typeof(UserContacts)] = ("Usuarios", "Contacto de usuario"),
        [typeof(UserRole)] = ("Usuarios", "Rol de usuario"),
        [typeof(Role)] = ("Usuarios", "Rol"),
        [typeof(Donation)] = ("Donaciones", "Donación"),
        [typeof(Volunteer)] = ("Voluntarios", "Voluntario"),
        [typeof(FosterHome)] = ("Casas cuna", "Casa cuna"),
        [typeof(AnimalFosterPlacement)] = ("Casas cuna", "Asignación a casa cuna"),
    };

    // Propiedades que sirven como nombre legible del elemento, en orden de preferencia.
    private static readonly string[] LabelProperties =
    {
        "AnimalName", "ApplicantName", "DonorName", "Name", "RoleName", "Username", "Email", "Location",
    };

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<AuditSaveChangesInterceptor> _logger;

    private List<PendingAudit>? _pending;
    private bool _writingAudit;

    public AuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor, ILogger<AuditSaveChangesInterceptor> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private sealed class PendingAudit
    {
        public required EntityEntry Entry { get; init; }
        public required EntityState State { get; init; }
        public Dictionary<string, object?>? OldValues { get; init; }
        public Dictionary<string, object?>? NewValues { get; set; }
        public required string ActionType { get; init; }
    }

    // ── Captura (antes de guardar: aquí todavía se ven los valores originales) ──

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Capture(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    // ── Escritura (después de guardar: aquí ya existen los IDs generados) ──

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        WriteAsync(eventData.Context, CancellationToken.None).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        await WriteAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        if (!_writingAudit) _pending = null;
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (!_writingAudit) _pending = null;
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void Capture(DbContext? context)
    {
        if (context == null || _writingAudit) return;

        _pending = new List<PendingAudit>();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog || !EntityInfo.ContainsKey(entry.Entity.GetType())) continue;

            switch (entry.State)
            {
                case EntityState.Added:
                    // Los valores se leen después de guardar, cuando ya tienen ID.
                    _pending.Add(new PendingAudit { Entry = entry, State = EntityState.Added, ActionType = "crear" });
                    break;

                case EntityState.Deleted:
                    _pending.Add(new PendingAudit
                    {
                        Entry = entry,
                        State = EntityState.Deleted,
                        ActionType = "eliminar",
                        OldValues = ReadValues(entry, original: true),
                    });
                    break;

                case EntityState.Modified:
                    var changed = entry.Properties
                        .Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue))
                        .ToList();

                    var passwordChanged = changed.Any(p => p.Metadata.Name == "PasswordHash");
                    var visible = changed.Where(p => !IgnoredProperties.Contains(p.Metadata.Name)).ToList();
                    if (visible.Count == 0 && !passwordChanged) break;

                    _pending.Add(new PendingAudit
                    {
                        Entry = entry,
                        State = EntityState.Modified,
                        ActionType = ClassifyModification(visible, passwordChanged),
                        OldValues = visible.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue),
                        NewValues = visible.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue),
                    });
                    break;
            }
        }
    }

    private static string ClassifyModification(List<PropertyEntry> visible, bool passwordChanged)
    {
        if (passwordChanged && visible.Count == 0) return "password";

        var validation = visible.FirstOrDefault(p => p.Metadata.Name == "ValidationStatus");
        if (validation?.CurrentValue is string status)
        {
            if (status.StartsWith("Aprob", StringComparison.OrdinalIgnoreCase)) return "aprobar";
            if (status.StartsWith("Rechaz", StringComparison.OrdinalIgnoreCase)) return "rechazar";
            return "estado";
        }

        return visible.All(p => StatusProperties.Contains(p.Metadata.Name)) ? "estado" : "editar";
    }

    private async Task WriteAsync(DbContext? context, CancellationToken cancellationToken)
    {
        if (context == null || _writingAudit || _pending == null || _pending.Count == 0)
        {
            if (!_writingAudit) _pending = null;
            return;
        }

        var pending = _pending;
        _pending = null;

        var actor = GetActor();
        var logs = pending.Select(p => BuildLog(p, actor)).ToList();

        await TrySaveAsync(context, logs, _logger, cancellationToken, () => _writingAudit = true, () => _writingAudit = false);
    }

    /// <summary>
    /// Guarda filas de auditoría sin poner en riesgo la operación principal. Lo usa también
    /// UserService para los inicios de sesión.
    /// </summary>
    public static async Task TrySaveAsync(
        DbContext context,
        List<AuditLog> logs,
        ILogger logger,
        CancellationToken cancellationToken = default,
        Action? before = null,
        Action? after = null)
    {
        if (logs.Count == 0) return;

        var transaction = context.Database.CurrentTransaction;
        const string savepoint = "audit_log";

        before?.Invoke();
        try
        {
            // En PostgreSQL un error dentro de una transacción la aborta entera; con el
            // savepoint se puede deshacer solo la auditoría y seguir con el resto.
            if (transaction != null) await transaction.CreateSavepointAsync(savepoint, cancellationToken);

            context.Set<AuditLog>().AddRange(logs);
            await context.SaveChangesAsync(cancellationToken);

            if (transaction != null) await transaction.ReleaseSavepointAsync(savepoint, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo escribir la auditoría ({Count} filas). ¿Se aplicó la migración AddAuditLogs?", logs.Count);

            foreach (var log in logs) context.Entry(log).State = EntityState.Detached;

            if (transaction != null)
            {
                try { await transaction.RollbackToSavepointAsync(savepoint, cancellationToken); }
                catch (Exception rollbackEx) { logger.LogError(rollbackEx, "No se pudo volver al savepoint de auditoría"); }
            }
        }
        finally
        {
            after?.Invoke();
        }
    }

    private AuditLog BuildLog(PendingAudit p, (string? UserId, string Username, string? Roles) actor)
    {
        var entity = p.Entry.Entity;
        var (module, label) = EntityInfo[entity.GetType()];

        var newValues = p.State == EntityState.Added ? ReadValues(p.Entry, original: false) : p.NewValues;
        var oldValues = p.OldValues;

        // Para un borrado, la vista de detalle muestra los campos de NewValues como "después: —".
        if (p.State == EntityState.Deleted && oldValues != null)
            newValues = oldValues.ToDictionary(kv => kv.Key, _ => (object?)null);

        var entityId = string.Join("-", p.Entry.Metadata.FindPrimaryKey()?.Properties
            .Select(k => p.Entry.Property(k.Name).CurrentValue?.ToString() ?? "") ?? []);

        var entityLabel = ReadLabel(p.Entry);

        var verb = p.ActionType switch
        {
            "crear" => "Creó",
            "eliminar" => "Eliminó",
            "aprobar" => "Aprobó",
            "rechazar" => "Rechazó",
            "estado" => "Cambió el estado de",
            "password" => "Cambió la contraseña de",
            _ => "Editó",
        };

        var target = string.IsNullOrWhiteSpace(entityLabel) ? $"{label} {entityId}" : $"{label} \"{entityLabel}\" ({entityId})";
        var description = p.State == EntityState.Modified && p.NewValues is { Count: > 0 }
            ? $"{verb} {target}. Campos: {string.Join(", ", p.NewValues.Keys)}."
            : $"{verb} {target}.";

        return new AuditLog
        {
            OccurredAt = DateTime.UtcNow,
            UserId = actor.UserId,
            Username = actor.Username,
            UserRoles = actor.Roles,
            Module = module,
            ActionType = p.ActionType,
            Action = $"{verb} {label}",
            Entity = p.Entry.Metadata.GetTableName() ?? entity.GetType().Name,
            EntityId = entityId,
            EntityLabel = Truncate(entityLabel, 200),
            Description = description,
            OldValues = Serialize(oldValues),
            NewValues = Serialize(newValues),
            Success = true,
        };
    }

    private (string? UserId, string Username, string? Roles) GetActor()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true) return (null, "public", null);

        var roles = string.Join(", ", user.FindAll(ClaimTypes.Role).Select(c => c.Value));
        return (
            user.FindFirstValue(ClaimTypes.NameIdentifier),
            user.FindFirstValue(ClaimTypes.Name) ?? "desconocido",
            string.IsNullOrWhiteSpace(roles) ? null : Truncate(roles, 200));
    }

    private static Dictionary<string, object?> ReadValues(EntityEntry entry, bool original)
    {
        return entry.Properties
            .Where(p => !IgnoredProperties.Contains(p.Metadata.Name))
            .ToDictionary(p => p.Metadata.Name, p => original ? p.OriginalValue : p.CurrentValue);
    }

    private static string? ReadLabel(EntityEntry entry)
    {
        foreach (var name in LabelProperties)
        {
            var prop = entry.Metadata.FindProperty(name);
            if (prop == null) continue;
            var value = entry.Property(name).CurrentValue?.ToString();
            if (!string.IsNullOrWhiteSpace(value)) return value;
        }

        var first = entry.Metadata.FindProperty("FirstName");
        var last = entry.Metadata.FindProperty("LastName");
        if (first != null)
        {
            var full = $"{entry.Property("FirstName").CurrentValue} {(last != null ? entry.Property("LastName").CurrentValue : "")}".Trim();
            if (!string.IsNullOrWhiteSpace(full)) return full;
        }

        return null;
    }

    private static string? Serialize(Dictionary<string, object?>? values)
    {
        if (values == null || values.Count == 0) return null;
        // char (Animal.Gender) se serializa como número por defecto; se pasa a texto.
        // '\0' se guarda como null: jsonb de PostgreSQL no acepta \u0000.
        var normalized = values.ToDictionary(kv => kv.Key, kv => kv.Value is char c ? (c == char.MinValue ? null : (object?)c.ToString()) : kv.Value);
        return JsonSerializer.Serialize(normalized, JsonOptions);
    }

    private static string? Truncate(string? value, int max) =>
        value == null || value.Length <= max ? value : value[..max];
}
