using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AnheloPets.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AnheloPets.API.Tests.Infrastructure;

/// <summary>Atajos comunes. Cada prueba usa correos únicos para no chocar con las demás.</summary>
[Collection(ApiCollection.Name)]
public abstract class TestBase
{
    protected const string Password = "Secreto123";

    protected readonly ApiFactory Factory;

    protected TestBase(ApiFactory factory)
    {
        Factory = factory;
    }

    protected static string UniqueEmail(string prefix = "user") =>
        $"{prefix}.{Guid.NewGuid():N}@test.cr";

    protected HttpClient Anonymous() => Factory.CreateClient();

    protected HttpClient As(string token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // user_profiles.national_id es único: cada usuario de prueba necesita su propia cédula.
    protected static string UniqueNationalId() => $"9-{Random.Shared.Next(1000, 9999)}-{Random.Shared.Next(10000, 99999)}";

    protected async Task<HttpResponseMessage> Register(string email, string password = Password, string name = "Persona Prueba", string? nationalId = null)
    {
        var reqCode = await Anonymous().PostAsJsonAsync("/api/auth/register/request-code", new { email, firstName = name });
        if (!reqCode.IsSuccessStatusCode) return reqCode;

        var code = Factory.Emails.LastRegistrationCodeFor(email) ?? string.Empty;

        return await Anonymous().PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password,
            firstName = name,
            phonePrimary = "+506 88888888",
            nationalId = nationalId ?? UniqueNationalId(),
            nationality = "Costa Rica",
            verificationCode = code,
        });
    }

    protected async Task<HttpResponseMessage> Login(string email, string password = Password) =>
        await Anonymous().PostAsJsonAsync("/api/auth/login", new { email, password });

    protected async Task<string> TokenFor(string email, string password = Password)
    {
        var response = await Login(email, password);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("token").GetString()!;
    }

    /// <summary>Usuario normal registrado + su token.</summary>
    protected async Task<(string Email, string Token)> NewUser(string prefix = "user")
    {
        var email = UniqueEmail(prefix);
        (await Register(email)).EnsureSuccessStatusCode();
        return (email, await TokenFor(email));
    }

    /// <summary>Usuario con rol Admin + su token (el token se emite después de asignar el rol).</summary>
    protected async Task<(string Email, string Token)> NewAdmin()
    {
        var email = UniqueEmail("admin");
        (await Register(email)).EnsureSuccessStatusCode();

        await using var db = Factory.NewDbContext();
        var userId = await UserIdOf(email);
        var adminRoleId = await db.Roles.Where(r => r.RoleName == "Admin").Select(r => r.RoleId).SingleAsync();
        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = adminRoleId, CreatedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();

        return (email, await TokenFor(email));
    }

    protected async Task<string> UserIdOf(string email)
    {
        await using var db = Factory.NewDbContext();
        return await db.UserContacts.Where(c => c.Email == email).Select(c => c.UserId).SingleAsync();
    }

    protected async Task<string> CreateAnimal(string adminToken, string name = "Luna")
    {
        var response = await As(adminToken).PostAsJsonAsync("/api/Animals", new
        {
            animalName = name,
            species = "Perro",
            breed = "Zaguate",
            sex = "H",
            animalStatus = "Disponible",
            healthStatus = "Sano",
            ageYears = 2,
        });
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        return json.GetProperty("id").GetString()!;
    }

    protected static object AdoptionRequest(string animalId, string email, bool livesInCostaRica = true, string? country = null) => new
    {
        animalId,
        applicantName = "Persona Prueba",
        nationalId = "1-1111-1111",
        email,
        phone = "+506 88888888",
        age = 30,
        hasWhatsapp = true,
        livesInCostaRica,
        foreignCountry = country,
        address = "San José",
        petNameSnapshot = "Luna",
        adoptionReasons = "Compañía",
        householdMembers = "2 adultos",
        profession = "Ingeniería",
        dailyRoutine = "Trabajo en casa",
        hoursAlone = "2",
    };
}
