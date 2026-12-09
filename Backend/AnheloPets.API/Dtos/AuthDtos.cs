using System.ComponentModel.DataAnnotations;

namespace AnheloPets.API.DTOs;

public class RegisterUserDto
{
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    public string PhonePrimary { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Nationality { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio.")]
    public string FirstName { get; set; } = string.Empty;

    public string? LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código de verificación es obligatorio.")]
    public string VerificationCode { get; set; } = string.Empty;
}

public class RegisterVerificationRequestDto
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string?[] Roles { get; set; } = [];
    public bool IsVolunteer { get; set; }
    public bool VolunteerActive { get; set; }
    public string? VolunteerValidationStatus { get; set; }
    public string? PhotoUrl { get; set; }
    public string? NationalId { get; set; }
    public string? PhonePrimary { get; set; }
    public DateTime? CreatedAt { get; set; }
}

public class ResetPasswordDto
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}

public class PasswordResetRequestDto
{
    public string Email { get; set; } = string.Empty;
}

public class PasswordResetVerifyDto
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class LoginDtoRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class AuthUserDto
{
    public string? UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public bool? IsVolunteer { get; set; }
    public bool? VolunteerActive { get; set; }
    public string? VolunteerValidationStatus { get; set; } = string.Empty;
    public string?[] Roles { get; set; } = new string?[] { };
    public string? PhotoUrl { get; set; }
    public string? NationalId { get; set; }
    public string? PhonePrimary { get; set; }
    public DateTime? CreatedAt { get; set; }
}
