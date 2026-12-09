using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AnheloPets.API.Data.Migrations
{
    /// <summary>
    /// Migración base del esquema que antes se creaba a mano con database/tables.sql.
    ///
    /// - Base existente (Supabase): las tablas ya están, así que NO ejecuta nada; solo
    ///   queda registrada en __EFMigrationsHistory como punto de partida.
    /// - Base vacía (desarrollo, pruebas, un entorno nuevo): crea las funciones que usa
    ///   la API (Data/Sql/Functions.sql) y todas las tablas (Data/Sql/Tables.sql).
    ///
    /// Así `dotnet ef database update` deja lista una base desde cero.
    /// </summary>
    public partial class BaselineExistingSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var functions = ReadSql("Functions.sql");
            var tables = ReadSql("Tables.sql");

            migrationBuilder.Sql($"""
                DO $baseline$
                BEGIN
                    IF to_regclass('anhelopets.users') IS NULL THEN
                        CREATE SCHEMA IF NOT EXISTS anhelopets;
                        PERFORM set_config('search_path', 'anhelopets, public', true);
                        -- fn_get_pet_catalog se crea antes que las tablas que consulta
                        -- (las tablas necesitan generate_id); como hace pg_dump, no se
                        -- valida el cuerpo de las funciones durante esta migración.
                        PERFORM set_config('check_function_bodies', 'off', true);
                        EXECUTE {Quote(functions)};
                        EXECUTE {Quote(tables)};
                    END IF;
                END
                $baseline$;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intencionalmente vacío: deshacer esta migración borraría todos los datos.
        }

        private static string ReadSql(string name)
        {
            var assembly = typeof(BaselineExistingSchema).Assembly;
            using var stream = assembly.GetManifestResourceStream($"AnheloPets.Sql.{name}")
                ?? throw new InvalidOperationException($"No se encontró el recurso SQL embebido {name}.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        /// <summary>Literal de texto PostgreSQL con dollar-quoting, para pasarlo a EXECUTE.</summary>
        private static string Quote(string sql)
        {
            const string tag = "$anhelo_sql$";
            if (sql.Contains(tag))
                throw new InvalidOperationException("El script SQL no puede contener " + tag);
            return tag + sql + tag;
        }
    }
}
