using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using AnheloPets.API.Data;
using AnheloPets.API.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AnheloPets.API.Services;

public interface IPasswordResetService
{
    /// <summary>Genera un código, lo guarda (hasheado) y lo envía por correo. No revela si la cuenta existe.</summary>
    Task RequestCode(string email);

    /// <summary>Comprueba el código sin consumirlo (para el paso intermedio del formulario).</summary>
    void VerifyCode(string email, string code);

    /// <summary>Comprueba y consume el código. Devuelve el userId dueño del correo.</summary>
    string ConsumeCode(string email, string code);
}

/// <summary>
/// Recuperación de contraseña con el código generado y validado en el servidor.
/// Antes el código se generaba y comparaba en el navegador y el endpoint de reset
/// aceptaba cualquier correo sin prueba alguna, lo que permitía tomar cualquier cuenta.
///
/// Los códigos viven en memoria (IMemoryCache): duran 15 minutos y se pierden si el
/// servidor reinicia, lo cual es aceptable para un código de un solo uso.
/// </summary>
public class PasswordResetService : IPasswordResetService
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(30);
    private const int MaxAttempts = 5;

    private readonly AnheloPetsDbContext _context;
    private readonly IMemoryCache _cache;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PasswordResetService> _logger;

    public PasswordResetService(
        AnheloPetsDbContext context,
        IMemoryCache cache,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<PasswordResetService> logger)
    {
        _context = context;
        _cache = cache;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    private sealed class ResetEntry
    {
        public required string UserId { get; init; }
        public required byte[] CodeHash { get; init; }
        public required DateTime CreatedAt { get; init; }
        public int Attempts { get; set; }
    }

    private static string Key(string email) => $"pwreset:{email.Trim().ToLowerInvariant()}";

    public async Task RequestCode(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new BadRequestException("El correo es obligatorio.");

        var normalized = email.Trim().ToLowerInvariant();

        if (_cache.TryGetValue(Key(normalized), out ResetEntry? existing) && existing != null
            && DateTime.UtcNow - existing.CreatedAt < ResendCooldown)
        {
            throw new ApiException("Espera unos segundos antes de pedir otro código.", 429, "RESET_COOLDOWN");
        }

        var row = await (
            from c in _context.UserContacts
            join u in _context.Users on c.UserId equals u.UserId
            join p in _context.UserProfiles on u.UserId equals p.UserId into profiles
            from p in profiles.DefaultIfEmpty()
            where c.Email.ToLower() == normalized && u.Active
            select new { u.UserId, c.Email, FirstName = p != null ? p.FirstName : null }
        ).FirstOrDefaultAsync();

        // Respuesta idéntica exista o no la cuenta, para no revelar qué correos están registrados.
        if (row?.UserId == null)
        {
            _logger.LogInformation("Password reset requested for unknown or inactive email");
            return;
        }

        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        await SendEmail(row.Email, string.IsNullOrWhiteSpace(row.FirstName) ? row.Email : row.FirstName, code);

        _cache.Set(Key(normalized), new ResetEntry
        {
            UserId = row.UserId,
            CodeHash = Hash(code),
            CreatedAt = DateTime.UtcNow,
        }, CodeLifetime);
    }

    public void VerifyCode(string email, string code) => Check(email, code, consume: false);

    public string ConsumeCode(string email, string code) => Check(email, code, consume: true);

    private string Check(string email, string code, bool consume)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(code))
            throw new BadRequestException("Correo y código son obligatorios.");

        var key = Key(email);
        if (!_cache.TryGetValue(key, out ResetEntry? entry) || entry == null)
            throw new BadRequestException("El código es incorrecto o expiró. Solicita uno nuevo.", "INVALID_RESET_CODE");

        if (!CryptographicOperations.FixedTimeEquals(Hash(code.Trim()), entry.CodeHash))
        {
            entry.Attempts++;
            if (entry.Attempts >= MaxAttempts)
            {
                _cache.Remove(key);
                throw new BadRequestException("Demasiados intentos. Solicita un código nuevo.", "INVALID_RESET_CODE");
            }
            throw new BadRequestException("El código es incorrecto. Intenta nuevamente.", "INVALID_RESET_CODE");
        }

        if (consume) _cache.Remove(key);
        return entry.UserId;
    }

    private static byte[] Hash(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));

    /// <summary>
    /// Envía el correo con la API REST de EmailJS (mismo servicio y plantilla que usaba el
    /// frontend). Requiere en EmailJS: Account → Security → "Allow EmailJS API for
    /// non-browser applications". Si la cuenta usa clave privada, se configura en
    /// EmailJs__PrivateKey.
    /// </summary>
    private async Task SendEmail(string toEmail, string userName, string code)
    {
        var serviceId = _configuration["EmailJs:ServiceId"];
        var templateId = _configuration["EmailJs:ResetTemplateId"];
        var publicKey = _configuration["EmailJs:PublicKey"];
        var privateKey = _configuration["EmailJs:PrivateKey"];

        if (string.IsNullOrWhiteSpace(serviceId) || string.IsNullOrWhiteSpace(templateId) || string.IsNullOrWhiteSpace(publicKey))
            throw new InvalidOperationException("EmailJs:ServiceId / ResetTemplateId / PublicKey no configurados.");

        var payload = new Dictionary<string, object?>
        {
            ["service_id"] = serviceId,
            ["template_id"] = templateId,
            ["user_id"] = publicKey,
            ["template_params"] = new Dictionary<string, string>
            {
                ["user_name"] = userName,
                ["reset_code"] = code,
                ["to_email"] = toEmail,
            },
        };
        if (!string.IsNullOrWhiteSpace(privateKey)) payload["accessToken"] = privateKey;

        var client = _httpClientFactory.CreateClient("EmailJs");
        var response = await client.PostAsJsonAsync("https://api.emailjs.com/api/v1.0/email/send", payload);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogError("EmailJS respondió {Status}: {Body}", (int)response.StatusCode, body);
            throw new ApiException("No se pudo enviar el correo. Intenta de nuevo más tarde.", 502, "EMAIL_SEND_FAILED");
        }
    }
}
