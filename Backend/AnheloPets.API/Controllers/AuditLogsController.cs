using AnheloPets.API.Data;
using AnheloPets.API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AnheloPets.API.Controllers;

/// <summary>Solo lectura: la auditoría la escribe el backend, nunca el cliente.</summary>
[ApiController]
[Route("api/audit-logs")]
[Authorize(Roles = "Admin")]
public class AuditLogsController : ControllerBase
{
    private const int MaxLimit = 5000;
    private readonly AnheloPetsDbContext _context;

    public AuditLogsController(AnheloPetsDbContext context)
    {
        _context = context;
    }

    /// <param name="from">Fecha inicial (incluida). Por defecto, hace 90 días.</param>
    /// <param name="to">Fecha final (incluida).</param>
    /// <param name="limit">Máximo de filas, las más recientes primero (tope 5000).</param>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null,
        [FromQuery] int limit = 2000)
    {
        var fromUtc = (from ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-90)))
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var query = _context.AuditLogs.AsNoTracking().Where(a => a.OccurredAt >= fromUtc);

        if (to.HasValue)
        {
            var toUtc = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(a => a.OccurredAt < toUtc);
        }

        var rows = await query
            .OrderByDescending(a => a.OccurredAt)
            .Take(Math.Clamp(limit, 1, MaxLimit))
            .Select(a => new AuditLogDto
            {
                AuditLogId = a.AuditLogId,
                OccurredAt = a.OccurredAt,
                UserId = a.UserId,
                Username = a.Username,
                UserRoles = a.UserRoles,
                Module = a.Module,
                ActionType = a.ActionType,
                Action = a.Action,
                Entity = a.Entity,
                EntityId = a.EntityId,
                EntityLabel = a.EntityLabel,
                Description = a.Description,
                OldValues = a.OldValues,
                NewValues = a.NewValues,
                Success = a.Success,
            })
            .ToListAsync();

        return Ok(rows);
    }
}
