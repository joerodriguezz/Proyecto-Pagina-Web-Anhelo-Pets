using System.Security.Claims;
using AnheloPets.API.DTOs;
using AnheloPets.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AnheloPets.API.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IPasswordResetService _passwordResetService;
    private readonly IRegistrationVerificationService _registrationVerificationService;

    public AuthController(
        IUserService userService,
        IPasswordResetService passwordResetService,
        IRegistrationVerificationService registrationVerificationService)
    {
        _userService = userService;
        _passwordResetService = passwordResetService;
        _registrationVerificationService = registrationVerificationService;
    }

    [EnableRateLimiting("auth")]
    [HttpPost("register/request-code")]
    public async Task<IActionResult> RequestRegistrationCode([FromBody] RegisterVerificationRequestDto request)
    {
        await _registrationVerificationService.RequestCode(request.Email, request.FirstName);
        return NoContent();
    }

    [EnableRateLimiting("auth")]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterUserDto request)
    {
        var result = await _userService.Register(request);
        return CreatedAtAction(nameof(Register), new { userId = result.UserId }, result);
    }

    /// <summary>
    /// Lo usa el formulario de registro antes de enviar el código de verificación,
    /// para no mandarle correos al dueño de una cuenta existente.
    /// </summary>
    [EnableRateLimiting("auth")]
    [HttpPost("email-available")]
    public async Task<IActionResult> EmailAvailable([FromBody] PasswordResetRequestDto request)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.Email)) return BadRequest();
        return Ok(new { available = await _userService.IsEmailAvailable(request.Email) });
    }

    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDtoRequest request)
    {
        if (request == null) return BadRequest();

        var result = await _userService.Login(request);
        return Ok(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var username = User.FindFirstValue(ClaimTypes.Name);
        if (string.IsNullOrWhiteSpace(username)) return Unauthorized();

        var result = await _userService.GetCurrentUser(username);
        if (result == null) return NotFound();

        return Ok(result);
    }

    [EnableRateLimiting("auth")]
    [HttpPost("password-reset/request")]
    public async Task<IActionResult> RequestPasswordReset([FromBody] PasswordResetRequestDto request)
    {
        if (request == null) return BadRequest();
        await _passwordResetService.RequestCode(request.Email);
        return NoContent();
    }

    [EnableRateLimiting("auth")]
    [HttpPost("password-reset/verify")]
    public IActionResult VerifyPasswordResetCode([FromBody] PasswordResetVerifyDto request)
    {
        if (request == null) return BadRequest();
        _passwordResetService.VerifyCode(request.Email, request.Code);
        return NoContent();
    }

    [EnableRateLimiting("auth")]
    [HttpPost("password-reset")]
    public async Task<IActionResult> ResetPasswordByEmail([FromBody] ResetPasswordDto request)
    {
        if (request == null) return BadRequest();
        await _userService.ResetPasswordByEmail(request);
        return NoContent();
    }

    [Authorize]
    [HttpPost("me/photo")]
    public async Task<IActionResult> UploadMyPhoto(IFormFile file)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var result = await _userService.UploadProfilePhoto(userId, file);
        if (result == null) return NotFound();

        return Ok(result);
    }

    [Authorize]
    [HttpDelete("me/photo")]
    public async Task<IActionResult> DeleteMyPhoto()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var result = await _userService.DeleteProfilePhoto(userId);
        if (result == null) return NotFound();

        return Ok(result);
    }
}
