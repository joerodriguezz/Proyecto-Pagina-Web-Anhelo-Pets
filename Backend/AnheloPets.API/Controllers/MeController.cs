using System.Security.Claims;
using AnheloPets.API.Data;
using AnheloPets.API.DTOs;
using AnheloPets.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AnheloPets.API.Controllers;

/// <summary>
/// Datos del usuario autenticado para su menú personal. Todo se filtra por el token,
/// nunca por un ID o correo enviado por el cliente.
/// </summary>
[ApiController]
[Route("api/me")]
[Authorize]
public class MeController : ControllerBase
{
    private readonly AnheloPetsDbContext _context;
    private readonly IUserService _userService;

    public MeController(AnheloPetsDbContext context, IUserService userService)
    {
        _context = context;
        _userService = userService;
    }

    [HttpGet("adoptions")]
    public async Task<IActionResult> MyAdoptions()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var rows = await _context.AdoptionRequests.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new MyAdoptionRequestDto
            {
                AdoptionRequestId = r.AdoptionRequestId ?? string.Empty,
                AnimalId = r.AnimalId,
                PetName = r.PetNameSnapshot,
                ValidationStatus = r.ValidationStatus,
                CreatedAt = r.CreatedAt,
                ValidatedAt = r.ValidatedAt,
            })
            .ToListAsync();

        return Ok(rows);
    }

    /// <summary>
    /// Las donaciones se hacen sin iniciar sesión y no guardan user_id: se asocian por
    /// el correo que el donante escribió, comparado con el correo de la cuenta.
    /// </summary>
    [HttpGet("donations")]
    public async Task<IActionResult> MyDonations()
    {
        var email = User.FindFirstValue(ClaimTypes.Email)?.Trim().ToLower();
        if (string.IsNullOrWhiteSpace(email)) return Unauthorized();

        var rows = await _context.Donations.AsNoTracking()
            .Where(d => d.Email.ToLower() == email)
            .OrderByDescending(d => d.DonatedAt)
            .Select(d => new MyDonationDto
            {
                DonationId = d.DonationId,
                Amount = d.Amount,
                Currency = d.Currency,
                Method = d.Method,
                DonatedAt = d.DonatedAt,
                Message = d.Message,
                ValidationStatus = d.ValidationStatus,
            })
            .ToListAsync();

        return Ok(rows);
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateMyProfileDto dto)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var result = await _userService.UpdateProfile(userId, dto);
        if (result == null) return NotFound();
        return Ok(result);
    }
}
