using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterVerificationDeclarationsFiscales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateSoumissionVerification",
                table: "DeclarationsFiscales",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DateValidation",
                table: "DeclarationsFiscales",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MotifRejet",
                table: "DeclarationsFiscales",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StatutVerification",
                table: "DeclarationsFiscales",
                type: "int",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateSoumissionVerification",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "DateValidation",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "MotifRejet",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "StatutVerification",
                table: "DeclarationsFiscales");
        }
    }
}
