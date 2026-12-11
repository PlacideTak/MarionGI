using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorrigerModelChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_HistoriquesStatutsUnitesLocatives_UniteLocativeId_DateChangement",
                table: "HistoriquesStatutsUnitesLocatives",
                newName: "IX_HistoriquesStatutsUnitesLocatives_Unite_DateChangement");

            migrationBuilder.AlterColumn<int>(
                name: "Statut",
                table: "Contrats",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.CreateTable(
                name: "ReglementsFiscaux",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeclarationFiscaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TypeReglement = table.Column<int>(type: "int", nullable: false),
                    Montant = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DatePaiement = table.Column<DateTime>(type: "datetime", nullable: false),
                    DateConfirmation = table.Column<DateTime>(type: "datetime", nullable: true),
                    ModePaiement = table.Column<int>(type: "int", nullable: false),
                    Statut = table.Column<int>(type: "int", nullable: false),
                    ReferencePaiement = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    ReferenceQuittance = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CheminJustificatif = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EnregistreParUtilisateurId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReglementsFiscaux", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReglementsFiscaux_DeclarationsFiscales_DeclarationFiscaleId",
                        column: x => x.DeclarationFiscaleId,
                        principalTable: "DeclarationsFiscales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReglementsFiscaux_DeclarationFiscaleId",
                table: "ReglementsFiscaux",
                column: "DeclarationFiscaleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReglementsFiscaux");

            migrationBuilder.RenameIndex(
                name: "IX_HistoriquesStatutsUnitesLocatives_Unite_DateChangement",
                table: "HistoriquesStatutsUnitesLocatives",
                newName: "IX_HistoriquesStatutsUnitesLocatives_UniteLocativeId_DateChangement");

            migrationBuilder.AlterColumn<int>(
                name: "Statut",
                table: "Contrats",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 0);
        }
    }
}
