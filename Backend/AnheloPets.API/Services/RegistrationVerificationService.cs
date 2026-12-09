using System.Security.Cryptography;
using System.Text;
using AnheloPets.API.Data;
using AnheloPets.API.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AnheloPets.API.Services;

public interface IRegistrationVerificationService
{
    Task RequestCode(string email, string firstName);
    void ConsumeCode(string email, string code);
}

/// <summary>
/// Genera, envía y valida en el servidor el código de verificación de correo
/// para el registro de cuentas nuevas (15 min, cooldown 30s, máx 5 intentos).
/// </summary>
public class RegistrationVerificationService : IRegistrationVerificationService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(30);
    private const int MaxAttempts = 5;

    private readonly AnheloPetsDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IEmailJsSender _emailJsSender;

    public RegistrationVerificationService(
        AnheloPetsDbContext context,
        IMemoryCache cache,
        IEmailJsSender emailJsSender)
    {
        _context = context;
        _cache = cache;
        _emailJsSender = emailJsSender;
    }

    private sealed class VerificationEntry
    {
        public required byte[] CodeHash { get; init; }
        public required DateTime CreatedAt { get; init; }
        public int Attempts { get; set; }
    }

    private static string Key(string email) => $"regverify:{email.Trim().ToLowerInvariant()}";

    public async Task RequestCode(string email, string firstName)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new BadRequestException("El correo es obligatorio.");

        var normalized = email.Trim().ToLowerInvariant();

        if (_cache.TryGetValue(Key(normalized), out VerificationEntry? existing) && existing != null
            && DateTime.UtcNow - existing.CreatedAt < ResendCooldown)
        {
            throw new ApiException("Espera unos segundos antes de pedir otro código.", 429, "VERIFY_COOLDOWN");
        }

        var emailInUse = await _context.UserContacts.AnyAsync(c => c.Email.ToLower() == normalized);
        if (emailInUse)
            throw new BadRequestException("Ya existe una cuenta con este correo.", "EMAIL_ALREADY_REGISTERED");

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        _cache.Set(Key(normalized), new VerificationEntry
        {
            CodeHash = Hash(code),
            CreatedAt = DateTime.UtcNow,
        }, CodeLifetime);

        var name = string.IsNullOrWhiteSpace(firstName) ? "Usuario" : firstName.Trim();
        await _emailJsSender.SendTemplateAsync("EmailJs:RegisterTemplateId", new Dictionary<string, string>
        {
            ["user_name"] = name,
            ["verification_code"] = code,
            ["to_email"] = email.Trim(),
        });
    }

    public void ConsumeCode(string email, string code)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
            throw new BadRequestException("El correo y el código de verificación son obligatorios.");

        var key = Key(email);
        if (!_cache.TryGetValue(key, out VerificationEntry? entry) || entry == null)
            throw new BadRequestException("El código es inválido o ya expiró. Solicita uno nuevo.", "INVALID_VERIFICATION_CODE");

        entry.Attempts++;
        if (entry.Attempts > MaxAttempts)
        {
            _cache.Remove(key);
            throw new ApiException("Demasiados intentos fallidos. Solicita un código nuevo.", 429, "TOO_MANY_ATTEMPTS");
        }

        var matches = CryptographicOperations.FixedTimeEquals(entry.CodeHash, Hash(code.Trim()));
        if (!matches)
            throw new BadRequestException("El código de verificación es incorrecto.", "INVALID_VERIFICATION_CODE");

        _cache.Remove(key);
    }

    private static byte[] Hash(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));
}
