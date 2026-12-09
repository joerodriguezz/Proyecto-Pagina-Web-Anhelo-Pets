using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AnheloPets.API.Tests.Infrastructure;

namespace AnheloPets.API.Tests;

public class AdoptionTests : TestBase
{
    public AdoptionTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Rechazar_otra_solicitud_no_libera_una_mascota_ya_adoptada()
    {
        var (_, admin) = await NewAdmin();
        var animalId = await CreateAnimal(admin);
        var (emailA, tokenA) = await NewUser("a");
        var (emailB, tokenB) = await NewUser("b");

        async Task<string> Submit(string token, string email)
        {
            var r = await As(token).PostAsJsonAsync("/api/adoption-requests", AdoptionRequest(animalId, email));
            r.EnsureSuccessStatusCode();
            return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("adoptionRequestId").GetString()!;
        }

        var requestA = await Submit(tokenA, emailA);
        var requestB = await Submit(tokenB, emailB);

        (await As(admin).PatchAsJsonAsync($"/api/adoption-requests/{requestA}/status", new { action = "Aprobar" })).EnsureSuccessStatusCode();
        (await As(admin).PatchAsJsonAsync($"/api/adoption-requests/{requestB}/status", new { action = "Rechazar" })).EnsureSuccessStatusCode();

        await using var db = Factory.NewDbContext();
        Assert.Equal("Adoptada", db.Animals.Single(a => a.AnimalId == animalId).AnimalStatus);
    }

    [Fact]
    public async Task Si_no_vive_en_Costa_Rica_el_pais_es_obligatorio()
    {
        var (_, admin) = await NewAdmin();
        var animalId = await CreateAnimal(admin);
        var (email, token) = await NewUser();

        var sinPais = await As(token).PostAsJsonAsync("/api/adoption-requests",
            AdoptionRequest(animalId, email, livesInCostaRica: false, country: ""));
        Assert.Equal(HttpStatusCode.BadRequest, sinPais.StatusCode);
        Assert.Contains("país", await sinPais.Content.ReadAsStringAsync());

        var conPais = await As(token).PostAsJsonAsync("/api/adoption-requests",
            AdoptionRequest(animalId, email, livesInCostaRica: false, country: "Panamá"));
        Assert.Equal(HttpStatusCode.Created, conPais.StatusCode);
    }

    [Fact]
    public async Task Menores_de_edad_no_pueden_solicitar()
    {
        var (_, admin) = await NewAdmin();
        var animalId = await CreateAnimal(admin);
        var (email, token) = await NewUser();

        var body = JsonSerializer.SerializeToNode(AdoptionRequest(animalId, email))!;
        body["age"] = 15;

        var response = await As(token).PostAsJsonAsync("/api/adoption-requests", body);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

public class MeTests : TestBase
{
    public MeTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Cada_usuario_ve_solo_sus_adopciones()
    {
        var (_, admin) = await NewAdmin();
        var animalId = await CreateAnimal(admin, "Kiwi");
        var (emailA, tokenA) = await NewUser("a");
        var (_, tokenB) = await NewUser("b");

        (await As(tokenA).PostAsJsonAsync("/api/adoption-requests", AdoptionRequest(animalId, emailA))).EnsureSuccessStatusCode();

        var mineA = await As(tokenA).GetFromJsonAsync<JsonElement>("/api/me/adoptions");
        var mineB = await As(tokenB).GetFromJsonAsync<JsonElement>("/api/me/adoptions");

        Assert.Equal(1, mineA.GetArrayLength());
        Assert.Equal(0, mineB.GetArrayLength());
    }

    [Fact]
    public async Task Las_donaciones_se_asocian_por_correo_sin_importar_mayusculas()
    {
        var (email, token) = await NewUser();

        var donation = await Anonymous().PostAsJsonAsync("/api/donations", new
        {
            donorName = "Persona Prueba",
            email = email.ToUpperInvariant(),
            phone = "88888888",
            method = "SINPE",
            currency = "CRC",
            amount = 5000,
            donatedAt = "2026-11-20",
            proofFile = "",
        });

        // La donación anónima puede requerir comprobante; si el backend la rechaza,
        // se inserta directamente para probar solo la asociación por correo.
        if (!donation.IsSuccessStatusCode)
        {
            await using var db = Factory.NewDbContext();
            db.Donations.Add(new AnheloPets.API.Models.Donation
            {
                DonorName = "Persona Prueba", Email = email.ToUpperInvariant(), Phone = "8", Method = "SINPE",
                Currency = "CRC", Amount = 5000, DonatedAt = new DateOnly(2026, 11, 20), ProofFile = "x",
            });
            await db.SaveChangesAsync();
        }

        var mine = await As(token).GetFromJsonAsync<JsonElement>("/api/me/donations");
        Assert.Equal(1, mine.GetArrayLength());
    }

    [Fact]
    public async Task Editar_perfil_guarda_de_verdad()
    {
        var (_, token) = await NewUser();

        var response = await As(token).PutAsJsonAsync("/api/me/profile",
            new { firstName = "Ana", lastName = "Mora Vargas", phonePrimary = "7777-7777" });
        response.EnsureSuccessStatusCode();

        var me = await As(token).GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("Mora Vargas", me.GetProperty("lastName").GetString());
        Assert.Equal("7777-7777", me.GetProperty("phonePrimary").GetString());
    }
}

public class AuditTests : TestBase
{
    public AuditTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Los_cambios_quedan_auditados_con_el_usuario_real()
    {
        var (adminEmail, admin) = await NewAdmin();
        var animalId = await CreateAnimal(admin, "Auditada");

        (await As(admin).PatchAsJsonAsync($"/api/Animals/{animalId}/status", "En proceso")).EnsureSuccessStatusCode();

        var logs = await As(admin).GetFromJsonAsync<JsonElement>("/api/audit-logs");
        var deEstaMascota = logs.EnumerateArray().Where(l => l.GetProperty("entityId").GetString() == animalId).ToList();
        var username = adminEmail.Split('@')[0];

        Assert.Contains(deEstaMascota, l => l.GetProperty("actionType").GetString() == "crear");
        Assert.Contains(deEstaMascota, l => l.GetProperty("actionType").GetString() == "estado");
        Assert.All(deEstaMascota, l => Assert.Equal(username, l.GetProperty("username").GetString()));
    }

    [Fact]
    public async Task Los_logins_fallidos_quedan_registrados_sin_la_contrasena()
    {
        var email = UniqueEmail();
        await Register(email);
        await Login(email, "ClaveEquivocada1");

        await using var db = Factory.NewDbContext();
        var username = email.Split('@')[0];
        var fallidos = db.AuditLogs.Where(a => a.Username == username && a.ActionType == "login" && !a.Success).ToList();

        Assert.Single(fallidos);
        Assert.DoesNotContain(db.AuditLogs.Where(a => a.Username == username).ToList(),
            a => (a.NewValues ?? "").Contains("PasswordHash") || (a.NewValues ?? "").Contains("pbkdf2"));
    }
}
