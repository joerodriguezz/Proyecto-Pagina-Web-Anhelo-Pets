using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AnheloPets.API.Data.Migrations
{
    /// <summary>
    /// Migración base: el esquema original se creó a mano (database/tables.sql y
    /// database/routines.sql) y ya existe en Supabase. Esta migración no ejecuta nada;
    /// solo deja registrado en __EFMigrationsHistory el punto de partida, para que las
    /// migraciones siguientes contengan únicamente los cambios nuevos.
    /// </summary>
    public partial class BaselineExistingSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
