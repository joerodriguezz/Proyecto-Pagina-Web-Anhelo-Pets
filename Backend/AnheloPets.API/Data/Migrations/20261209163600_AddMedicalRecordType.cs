using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AnheloPets.API.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMedicalRecordType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "record_type",
                schema: "anhelopets",
                table: "animal_medical_records",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "record_type",
                schema: "anhelopets",
                table: "animal_medical_records");
        }
    }
}
