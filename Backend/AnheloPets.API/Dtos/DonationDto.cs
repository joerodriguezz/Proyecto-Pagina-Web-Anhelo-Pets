using System.ComponentModel.DataAnnotations;

namespace AnheloPets.API.DTOs;

public class DonationDto
{
    public long DonationId { get; set; }
    public string DonorName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateOnly DonatedAt { get; set; }
    public string? Message { get; set; }
    public string ProofFile { get; set; } = string.Empty;
    public string ValidationStatus { get; set; } = "Pendiente";
    public DateTime? CreatedAt { get; set; }
}

public class SubmitDonationDto
{
    [Required(ErrorMessage = "El nombre del donante es obligatorio.")]
    public string DonorName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El formato del correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "El método de donación es obligatorio.")]
    public string Method { get; set; } = string.Empty;

    [Required(ErrorMessage = "La moneda es obligatoria.")]
    public string Currency { get; set; } = string.Empty;

    [Range(1, double.MaxValue, ErrorMessage = "El monto debe ser mayor a 0.")]
    public decimal Amount { get; set; }

    public DateOnly DonatedAt { get; set; }
    public string? Message { get; set; }
    public string ProofFile { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = "public";
}

public class UpdateDonationStatusDto
{
    /// <summary>Lo llena AuditActorFilter con el usuario del token; no se acepta del cliente.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ValidatedByUserId { get; set; }

    // action: 'Aprobar' | 'Rechazar'
    public string Action { get; set; } = string.Empty;
    public string? ValidationNotes { get; set; }
    public string ModifiedBy { get; set; } = "admin";
}
