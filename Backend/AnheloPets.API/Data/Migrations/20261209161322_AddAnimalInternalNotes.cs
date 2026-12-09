using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AnheloPets.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAnimalInternalNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "internal_notes",
                schema: "anhelopets",
                table: "animals",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "internal_notes",
                schema: "anhelopets",
                table: "animals");
        }
    }
}
