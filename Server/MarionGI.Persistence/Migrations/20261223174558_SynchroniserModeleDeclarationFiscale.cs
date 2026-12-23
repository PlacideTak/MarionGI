using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SynchroniserModeleDeclarationFiscale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_RevenusFonciers_Societe_Annee",
                table: "DeclarationsFiscales",
                columns: new[] { "SocieteId", "AnneeFiscale" },
                unique: true,
                filter: "[EstSupprime] = 0 AND [TypeImpot] = 2 AND [BienImmobilierId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_RevenusFonciers_Societe_Annee",
                table: "DeclarationsFiscales");
        }
    }
}
