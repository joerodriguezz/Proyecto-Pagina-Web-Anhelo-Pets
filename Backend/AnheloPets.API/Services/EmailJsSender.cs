using System.Net.Http.Json;
using AnheloPets.API.Exceptions;

namespace AnheloPets.API.Services;

/// <summary>
/// Cliente compartido para enviar correos transaccionales mediante la API REST de EmailJS.
/// </summary>
public interface IEmailJsSender
{
    Task SendTemplateAsync(string templateConfigKey, Dictionary<string, string> templateParams);
}

public class EmailJsSender : IEmailJsSender
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailJsSender> _logger;

    public EmailJsSender(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<EmailJsSender> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendTemplateAsync(string templateConfigKey, Dictionary<string, string> templateParams)
    {
        var serviceId = _configuration["EmailJs:ServiceId"];
        var templateId = _configuration[templateConfigKey];
        var publicKey = _configuration["EmailJs:PublicKey"];
        var privateKey = _configuration["EmailJs:PrivateKey"];

        if (string.IsNullOrWhiteSpace(serviceId) || string.IsNullOrWhiteSpace(templateId) || string.IsNullOrWhiteSpace(publicKey))
            throw new InvalidOperationException($"EmailJs:ServiceId / {templateConfigKey} / PublicKey no configurados.");

        var payload = new Dictionary<string, object?>
        {
            ["service_id"] = serviceId,
            ["template_id"] = templateId,
            ["user_id"] = publicKey,
            ["template_params"] = templateParams,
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
