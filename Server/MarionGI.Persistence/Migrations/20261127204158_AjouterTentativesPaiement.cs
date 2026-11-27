using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterTentativesPaiement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TentativesPaiement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaiementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferenceExterne = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TransIdFapshi = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Statut = table.Column<int>(type: "int", nullable: false),
                    DateInitiation = table.Column<DateTime>(type: "datetime", nullable: false),
                    DateConfirmation = table.Column<DateTime>(type: "datetime", nullable: true),
                    MotifEchec = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TentativesPaiement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TentativesPaiement_Paiements_PaiementId",
                        column: x => x.PaiementId,
                        principalTable: "Paiements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TentativesPaiement_PaiementId",
                table: "TentativesPaiement",
                column: "PaiementId");

            migrationBuilder.CreateIndex(
                name: "IX_TentativesPaiement_ReferenceExterne",
                table: "TentativesPaiement",
                column: "ReferenceExterne",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TentativesPaiement_TransIdFapshi",
                table: "TentativesPaiement",
                column: "TransIdFapshi",
                unique: true,
                filter: "[TransIdFapshi] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TentativesPaiement");
        }
    }
}
