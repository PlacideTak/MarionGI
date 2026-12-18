using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterIndexUniqueReferenceReglementFiscal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReglementsFiscaux_DeclarationFiscaleId",
                table: "ReglementsFiscaux");

            migrationBuilder.CreateIndex(
                name: "IX_ReglementsFiscaux_Declaration_Reference",
                table: "ReglementsFiscaux",
                columns: new[] { "DeclarationFiscaleId", "ReferencePaiement" },
                unique: true,
                filter: "[ReferencePaiement] IS NOT NULL AND [EstSupprime] = 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ReglementsFiscaux_Declaration_Reference",
                table: "ReglementsFiscaux");

            migrationBuilder.CreateIndex(
                name: "IX_ReglementsFiscaux_DeclarationFiscaleId",
                table: "ReglementsFiscaux",
                column: "DeclarationFiscaleId");
        }
    }
}
