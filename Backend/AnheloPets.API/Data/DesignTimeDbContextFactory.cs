using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AnheloPets.API.Data;

/// <summary>
/// La usa solo la herramienta `dotnet ef` (migrations add / database update), así no
/// necesita arrancar Program.cs, que exige las claves de JWT y Supabase.
///
/// La cadena de conexión se toma de la variable ConnectionStrings__DefaultConnection
/// o de user-secrets. Para `migrations add` no hace falta una base real.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AnheloPetsDbContext>
{
    public AnheloPetsDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<DesignTimeDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Database=design_time_only;Username=x;Password=x";

        var options = new DbContextOptionsBuilder<AnheloPetsDbContext>()
            .UseNpgsql(connectionString, AnheloPetsDbContext.ConfigureNpgsql)
            .Options;

        return new AnheloPetsDbContext(options);
    }
}
