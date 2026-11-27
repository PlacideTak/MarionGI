using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterIndexUniqueTentativeEnAttente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TentativesPaiement_PaiementId",
                table: "TentativesPaiement");

            migrationBuilder.CreateIndex(
                name: "IX_TentativesPaiement_PaiementId_EnAttente",
                table: "TentativesPaiement",
                column: "PaiementId",
                unique: true,
                filter: "[EstSupprime] = 0 AND [Statut] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TentativesPaiement_PaiementId_EnAttente",
                table: "TentativesPaiement");

            migrationBuilder.CreateIndex(
                name: "IX_TentativesPaiement_PaiementId",
                table: "TentativesPaiement",
                column: "PaiementId");
        }
    }
}
