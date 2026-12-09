using System.Net;
using System.Text.Json;
using AnheloPets.API.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace AnheloPets.API.Tests.Infrastructure;

/// <summary>
/// Levanta la API completa contra un PostgreSQL real (contenedor temporal) con el
/// esquema creado por las migraciones de EF, igual que en un entorno nuevo.
/// Requiere Docker.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:16").Build();

    /// <summary>Correos que la API "envió" por EmailJS (capturados, nunca salen a internet).</summary>
    public FakeEmailHandler Emails { get; } = new();

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        // Program.cs lee estas claves al construir el host, antes de cualquier override:
        // por eso van como variables de entorno.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", _db.GetConnectionString());
        Environment.SetEnvironmentVariable("Jwt__SigningKey", "clave-de-pruebas-clave-de-pruebas-1234567890");
        Environment.SetEnvironmentVariable("Supabase__ServiceKey", "no-se-usa-en-pruebas");

        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AnheloPetsDbContext>().Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient("EmailJs").ConfigurePrimaryHttpMessageHandler(() => Emails);
        });
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }

    public AnheloPetsDbContext NewDbContext() =>
        Services.CreateScope().ServiceProvider.GetRequiredService<AnheloPetsDbContext>();
}

/// <summary>Sustituye a la API de EmailJS: guarda cada envío y responde 200.</summary>
public class FakeEmailHandler : HttpMessageHandler
{
    private readonly List<JsonElement> _sent = new();

    public IReadOnlyList<JsonElement> Sent
    {
        get { lock (_sent) return _sent.ToList(); }
    }

    /// <summary>Último código de recuperación enviado a ese correo.</summary>
    public string? LastResetCodeFor(string email) =>
        Sent.LastOrDefault(e =>
                e.GetProperty("template_params").GetProperty("to_email").GetString()!
                    .Equals(email, StringComparison.OrdinalIgnoreCase)
                && e.GetProperty("template_params").TryGetProperty("reset_code", out _))
            .ValueKindOrDefault()?.GetProperty("template_params").GetProperty("reset_code").GetString();

    /// <summary>Último código de verificación de registro enviado a ese correo.</summary>
    public string? LastRegistrationCodeFor(string email) =>
        Sent.LastOrDefault(e =>
                e.GetProperty("template_params").GetProperty("to_email").GetString()!
                    .Equals(email, StringComparison.OrdinalIgnoreCase)
                && e.GetProperty("template_params").TryGetProperty("verification_code", out _))
            .ValueKindOrDefault()?.GetProperty("template_params").GetProperty("verification_code").GetString();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = await request.Content!.ReadAsStringAsync(ct);
        lock (_sent) _sent.Add(JsonDocument.Parse(body).RootElement.Clone());
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("OK") };
    }
}

internal static class JsonElementExtensions
{
    public static JsonElement? ValueKindOrDefault(this JsonElement e) =>
        e.ValueKind == JsonValueKind.Undefined ? null : e;
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}
