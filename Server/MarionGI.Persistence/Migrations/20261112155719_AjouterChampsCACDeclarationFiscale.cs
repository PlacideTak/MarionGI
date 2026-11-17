using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterChampsCACDeclarationFiscale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MontantCac",
                table: "DeclarationsFiscales",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MontantImpotPrincipal",
                table: "DeclarationsFiscales",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TauxCac",
                table: "DeclarationsFiscales",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MontantCac",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "MontantImpotPrincipal",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "TauxCac",
                table: "DeclarationsFiscales");
        }
    }
}
