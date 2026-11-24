namespace AnheloPets.API.DTOs;

/// <summary>Una solicitud de adopción vista por quien la envió (sin notas internas del admin).</summary>
public class MyAdoptionRequestDto
{
    public string AdoptionRequestId { get; set; } = string.Empty;
    public string AnimalId { get; set; } = string.Empty;
    public string PetName { get; set; } = string.Empty;
    public string ValidationStatus { get; set; } = "Pendiente";
    public DateTime? CreatedAt { get; set; }
    public DateTime? ValidatedAt { get; set; }
}

/// <summary>Una donación vista por quien la hizo (sin comprobante ni notas internas).</summary>
public class MyDonationDto
{
    public long DonationId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public DateOnly DonatedAt { get; set; }
    public string? Message { get; set; }
    public string ValidationStatus { get; set; } = "Pendiente";
}

/// <summary>
/// Datos que el usuario puede cambiar de su propio perfil. El correo no se edita aquí:
/// es el identificador de inicio de sesión y cambiarlo requiere verificar el correo nuevo.
/// </summary>
public class UpdateMyProfileDto
{
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string PhonePrimary { get; set; } = string.Empty;
}
