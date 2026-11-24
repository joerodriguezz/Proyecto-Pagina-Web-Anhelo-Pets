using System.ComponentModel.DataAnnotations;

namespace AnheloPets.API.DTOs;

public class AdoptionRequestDto
{
    public string AdoptionRequestId { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string AnimalId { get; set; } = string.Empty;
    public string ApplicantName { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public int Age { get; set; }
    public bool HasWhatsapp { get; set; }
    public bool LivesInCostaRica { get; set; }
    public string? ForeignCountry { get; set; }
    public string Address { get; set; } = string.Empty;
    public string PetNameSnapshot { get; set; } = string.Empty;
    public string? ReasonForPet { get; set; }
    public string AdoptionReasons { get; set; } = string.Empty;
    public string HouseholdMembers { get; set; } = string.Empty;
    public string? OtherPets { get; set; }
    public string Profession { get; set; } = string.Empty;
    public string DailyRoutine { get; set; } = string.Empty;
    public string HoursAlone { get; set; } = string.Empty;
    public string ValidationStatus { get; set; } = "Pendiente";
    public string? ValidationNotes { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public DateTime? CreatedAt { get; set; }
}

/// <summary>Envío público del formulario de adopción. UserId no viaja acá: se resuelve del JWT en el controller.</summary>
public class SubmitAdoptionRequestDto : IValidatableObject
{
    [Required(ErrorMessage = "La mascota es obligatoria.")]
    public string AnimalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(150)]
    public string ApplicantName { get; set; } = string.Empty;

    [Required(ErrorMessage = "La cédula es obligatoria.")]
    [StringLength(50)]
    public string NationalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Range(18, 120, ErrorMessage = "Debes ser mayor de edad para adoptar.")]
    public int Age { get; set; }

    public bool HasWhatsapp { get; set; }
    public bool LivesInCostaRica { get; set; } = true;
    public string? ForeignCountry { get; set; }

    [Required(ErrorMessage = "La dirección es obligatoria.")]
    public string Address { get; set; } = string.Empty;

    public string PetNameSnapshot { get; set; } = string.Empty;
    public string? ReasonForPet { get; set; }

    [Required(ErrorMessage = "Los motivos de adopción son obligatorios.")]
    public string AdoptionReasons { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indica con quiénes vives.")]
    public string HouseholdMembers { get; set; } = string.Empty;

    public string? OtherPets { get; set; }

    [Required(ErrorMessage = "La profesión es obligatoria.")]
    public string Profession { get; set; } = string.Empty;

    [Required(ErrorMessage = "La rutina diaria es obligatoria.")]
    public string DailyRoutine { get; set; } = string.Empty;

    [Required(ErrorMessage = "Indica cuántas horas estaría sola la mascota.")]
    public string HoursAlone { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!LivesInCostaRica && string.IsNullOrWhiteSpace(ForeignCountry))
        {
            yield return new ValidationResult(
                "Indica el país donde vives.",
                new[] { nameof(ForeignCountry) });
        }
    }
}

/// <summary>Acción administrativa: Proceso | Aprobar | Rechazar.</summary>
public class UpdateAdoptionRequestStatusDto
{
    /// <summary>Lo llena AuditActorFilter con el usuario del token; no se acepta del cliente.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string? ValidatedByUserId { get; set; }

    public string Action { get; set; } = string.Empty;
    public string? ValidationNotes { get; set; }
    public string ModifiedBy { get; set; } = "admin";
}
