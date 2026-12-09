using System.Net;
using System.Net.Http.Json;
using AnheloPets.API.Tests.Infrastructure;

namespace AnheloPets.API.Tests;

/// <summary>Endpoints que antes estaban abiertos a cualquiera (revisión de seguridad).</summary>
public class AuthorizationTests : TestBase
{
    public AuthorizationTests(ApiFactory factory) : base(factory) { }

    public static TheoryData<string, string> SoloAdmin => new()
    {
        { "GET", "/api/users" },
        { "GET", "/api/audit-logs" },
        { "GET", "/api/donations" },
        { "GET", "/api/adoption-requests" },
        { "GET", "/api/MedicalRecords" },
        { "POST", "/api/MedicalRecords/batch" },
        { "GET", "/api/Rescates" },
        { "DELETE", "/api/Rescates/1" },
        { "GET", "/api/veterinarians" },
        { "GET", "/api/foster-placements" },
        { "POST", "/api/Animals" },
        { "PUT", "/api/Animals/ANM-000001" },
        { "PATCH", "/api/Animals/ANM-000001/status" },
        { "GET", "/api/volunteers" },
        { "GET", "/api/volunteers/VOL-000001" },
        { "GET", "/api/volunteers/by-email/alguien@test.cr" },
        { "PUT", "/api/volunteers/VOL-000001" },
    };

    private static HttpRequestMessage Request(string method, string url) =>
        new(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };

    [Theory]
    [MemberData(nameof(SoloAdmin))]
    public async Task Sin_token_da_401(string method, string url)
    {
        var response = await Anonymous().SendAsync(Request(method, url));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [MemberData(nameof(SoloAdmin))]
    public async Task Usuario_normal_da_403(string method, string url)
    {
        var (_, token) = await NewUser();
        var response = await As(token).SendAsync(Request(method, url));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task El_catalogo_de_mascotas_sigue_siendo_publico()
    {
        Assert.Equal(HttpStatusCode.OK, (await Anonymous().GetAsync("/api/Animals")).StatusCode);
    }

    [Fact]
    public async Task La_auditoria_no_acepta_firmas_falsas_del_cliente()
    {
        var (adminEmail, token) = await NewAdmin();
        var roleName = $"Rol-{Guid.NewGuid():N}"[..20];

        var response = await As(token).PostAsJsonAsync("/api/roles",
            new { roleName, roleAccess = "lectura", createdBy = "hacker" });
        response.EnsureSuccessStatusCode();

        await using var db = Factory.NewDbContext();
        var createdBy = db.Roles.Single(r => r.RoleName == roleName).CreatedBy;
        Assert.Equal(adminEmail.Split('@')[0], createdBy);
    }
}
