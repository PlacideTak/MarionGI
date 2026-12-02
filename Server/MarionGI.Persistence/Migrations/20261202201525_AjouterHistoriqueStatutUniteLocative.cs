using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterHistoriqueStatutUniteLocative : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistoriquesStatutsUnitesLocatives",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UniteLocativeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AncienStatut = table.Column<int>(type: "int", nullable: true),
                    NouveauStatut = table.Column<int>(type: "int", nullable: false),
                    DateChangement = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstEtatInitial = table.Column<bool>(type: "bit", nullable: false),
                    Observations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistoriquesStatutsUnitesLocatives", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistoriquesStatutsUnitesLocatives_UnitesLocatives_UniteLocativeId",
                        column: x => x.UniteLocativeId,
                        principalTable: "UnitesLocatives",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HistoriquesStatutsUnitesLocatives_UniteLocativeId_DateChangement",
                table: "HistoriquesStatutsUnitesLocatives",
                columns: new[] { "UniteLocativeId", "DateChangement" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HistoriquesStatutsUnitesLocatives");
        }
    }
}
