using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc.Filters;

namespace AnheloPets.API.Filters;

/// <summary>
/// Los DTOs traen CreatedBy/ModifiedBy y antes se guardaba lo que mandara el cliente,
/// así que cualquiera podía firmar cambios a nombre de otro. Este filtro los pisa con
/// el usuario del token (o "public" si la petición es anónima), y llena
/// ValidatedByUserId con el userId real de quien aprueba/rechaza.
/// </summary>
public class AuditActorFilter : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var user = context.HttpContext.User;
        var authenticated = user.Identity?.IsAuthenticated == true;
        var actor = authenticated ? user.FindFirstValue(ClaimTypes.Name) ?? "unknown" : "public";
        var userId = authenticated ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

        foreach (var arg in context.ActionArguments.Values)
        {
            // Acepta un DTO suelto o una lista de DTOs (p. ej. POST /api/MedicalRecords/batch).
            var items = arg is System.Collections.IEnumerable list and not string
                ? list.Cast<object?>()
                : new[] { arg };

            foreach (var item in items)
            {
                if (item == null || item.GetType().Namespace != "AnheloPets.API.DTOs") continue;

                Set(item, "CreatedBy", actor);
                Set(item, "ModifiedBy", actor);
                Set(item, "ValidatedByUserId", userId);
            }
        }
    }

    public void OnActionExecuted(ActionExecutedContext context) { }

    private static void Set(object target, string name, string? value)
    {
        var prop = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
        {
            prop.SetValue(target, value);
        }
    }
}
