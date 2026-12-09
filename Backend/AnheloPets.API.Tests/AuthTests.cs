using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AnheloPets.API.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace AnheloPets.API.Tests;

public class AuthTests : TestBase
{
    public AuthTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Sin_codigo_valido_no_se_puede_registrar()
    {
        var email = UniqueEmail();
        var response = await Anonymous().PostAsJsonAsync("/api/auth/register", new
        {
            email,
            password = Password,
            firstName = "Persona Prueba",
            phonePrimary = "+506 88888888",
            nationalId = UniqueNationalId(),
            nationality = "Costa Rica",
            verificationCode = "000000",
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Registro_y_login_funcionan()
    {
        var email = UniqueEmail();
        Assert.Equal(HttpStatusCode.Created, (await Register(email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(email)).StatusCode);
    }

    [Fact]
    public async Task Login_no_distingue_mayusculas_en_el_correo()
    {
        var email = UniqueEmail();
        await Register(email);
        Assert.Equal(HttpStatusCode.OK, (await Login(email.ToUpperInvariant())).StatusCode);
    }

    [Fact]
    public async Task Contrasena_incorrecta_da_401()
    {
        var email = UniqueEmail();
        await Register(email);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(email, "otra-clave-123")).StatusCode);
    }

    [Fact]
    public async Task No_se_puede_registrar_el_mismo_correo_con_otras_mayusculas()
    {
        var email = UniqueEmail();
        await Register(email);
        Assert.Equal(HttpStatusCode.BadRequest, (await Register(email.ToUpperInvariant())).StatusCode);
    }

    [Fact]
    public async Task Cedula_repetida_da_un_error_claro_y_no_un_500()
    {
        var cedula = UniqueNationalId();
        await Register(UniqueEmail(), nationalId: cedula);

        var response = await Register(UniqueEmail(), nationalId: cedula);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("cédula", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Email_available_detecta_correos_registrados()
    {
        var email = UniqueEmail();
        await Register(email);

        async Task<bool> Available(string e)
        {
            var r = await Anonymous().PostAsJsonAsync("/api/auth/email-available", new { email = e });
            return (await r.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("available").GetBoolean();
        }

        Assert.False(await Available(email.ToUpperInvariant()));
        Assert.True(await Available(UniqueEmail("libre")));
    }

    [Fact]
    public async Task Cuenta_desactivada_no_inicia_sesion_y_su_token_deja_de_servir()
    {
        var (email, token) = await NewUser();
        Assert.Equal(HttpStatusCode.OK, (await As(token).GetAsync("/api/auth/me")).StatusCode);

        await using (var db = Factory.NewDbContext())
        {
            var user = await db.Users.SingleAsync(u => u.UserId == db.UserContacts.Single(c => c.Email == email).UserId);
            user.Active = false;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(email)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await As(token).GetAsync("/api/auth/me")).StatusCode);
    }
}

public class PasswordResetTests : TestBase
{
    public PasswordResetTests(ApiFactory factory) : base(factory) { }

    [Fact]
    public async Task Sin_codigo_valido_no_se_puede_cambiar_la_contrasena_de_nadie()
    {
        var email = UniqueEmail();
        await Register(email);

        var response = await Anonymous().PostAsJsonAsync("/api/auth/password-reset",
            new { email, code = "123456", newPassword = "Hackeada123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(email)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(email, "Hackeada123")).StatusCode);
    }

    [Fact]
    public async Task Flujo_completo_con_el_codigo_enviado_por_correo()
    {
        var email = UniqueEmail();
        await Register(email);
        var client = Anonymous();

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("/api/auth/password-reset/request", new { email })).StatusCode);

        var code = Factory.Emails.LastResetCodeFor(email);
        Assert.False(string.IsNullOrEmpty(code));

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("/api/auth/password-reset/verify", new { email, code })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsJsonAsync("/api/auth/password-reset", new { email, code, newPassword = "NuevaClave123" })).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Login(email, "NuevaClave123")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(email)).StatusCode);

        // El código es de un solo uso.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsJsonAsync("/api/auth/password-reset", new { email, code, newPassword = "OtraClave123" })).StatusCode);
    }

    [Fact]
    public async Task Pedir_codigo_para_un_correo_inexistente_responde_igual_y_no_envia_nada()
    {
        var email = UniqueEmail("nadie");
        var response = await Anonymous().PostAsJsonAsync("/api/auth/password-reset/request", new { email });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(Factory.Emails.LastResetCodeFor(email));
    }
}
