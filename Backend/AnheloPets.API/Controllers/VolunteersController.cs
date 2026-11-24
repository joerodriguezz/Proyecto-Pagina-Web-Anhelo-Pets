using System.Security.Claims;
using AnheloPets.API.DTOs;
using AnheloPets.API.Exceptions;
using AnheloPets.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AnheloPets.API.Controllers;

[ApiController]
[Route("api/volunteers")]
public class VolunteersController : ControllerBase
{
    private readonly IVolunteerService _volunteerService;

    public VolunteersController(IVolunteerService volunteerService)
    {
        _volunteerService = volunteerService;
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _volunteerService.GetAll());

    [Authorize(Roles = "Admin")]
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        try
        {
            return Ok(await _volunteerService.GetById(id));
        }
        catch (ApiException ex) when (ex.StatusCode == 404)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>La solicitud del usuario autenticado. Null si todavía no envió una.</summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetMine()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email)) return Unauthorized();
        return Ok(await _volunteerService.GetByEmail(email));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("by-email/{email}")]
    public async Task<IActionResult> GetByEmail(string email)
    {
        return Ok(await _volunteerService.GetByEmail(email));
    }

    /// <summary>
    /// Envío del formulario por el usuario autenticado. El correo sale del token, no del
    /// cuerpo: así nadie puede crear o reescribir la solicitud (cédula, teléfono) de otra persona.
    /// </summary>
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Submit([FromBody] SubmitVolunteerApplicationDto application)
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email)) return Unauthorized();

        application.Email = email;
        application.CreatedBy = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "public";
        var created = await _volunteerService.Submit(application);
        return CreatedAtAction(nameof(GetById), new { id = created.VolunteerId }, created);
    }

    /// <summary>Alta rápida desde el panel: crea la cuenta y el voluntariado ya aprobados.</summary>
    [Authorize(Roles = "Admin")]
    [HttpPost("quick-add")]
    public async Task<IActionResult> CreateApproved([FromBody] CreateApprovedVolunteerDto dto)
    {
        var created = await _volunteerService.CreateApproved(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.VolunteerId }, created);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateVolunteerDto volunteer)
    {
        return Ok(await _volunteerService.Update(id, volunteer));
    }

    /// <summary>Acciones administrativas: Aprobar | Rechazar | Inactivar | Reactivar.</summary>
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id}/status")]
    public async Task<IActionResult> UpdateStatus(string id, [FromBody] UpdateVolunteerStatusDto status)
    {
        return Ok(await _volunteerService.UpdateStatus(id, status));
    }
}
