using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterPaiementsChargesBiens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DatePaiement",
                table: "ChargesBiens");

            migrationBuilder.CreateTable(
                name: "PaiementsChargesBiens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChargeBienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MontantPaye = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DatePaiement = table.Column<DateTime>(type: "datetime", nullable: false),
                    ModePaiement = table.Column<int>(type: "int", nullable: false),
                    ReferencePaiement = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    CheminJustificatif = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaiementsChargesBiens", x => x.Id);
                    table.CheckConstraint("CK_PaiementsChargesBiens_MontantPaye", "[MontantPaye] > 0");
                    table.ForeignKey(
                        name: "FK_PaiementsChargesBiens_ChargesBiens_ChargeBienId",
                        column: x => x.ChargeBienId,
                        principalTable: "ChargesBiens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RemboursementCaution",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContratId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MontantRembourse = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DateRemboursement = table.Column<DateTime>(type: "datetime", nullable: false),
                    ModePaiement = table.Column<int>(type: "int", nullable: false),
                    ReferencePaiement = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CheminJustificatif = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RemboursementCaution", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RemboursementCaution_Contrats_ContratId",
                        column: x => x.ContratId,
                        principalTable: "Contrats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RetenueCaution",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContratId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MontantRetenu = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DateRetenue = table.Column<DateTime>(type: "datetime", nullable: false),
                    Motif = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CheminJustificatif = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Observations = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RetenueCaution", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RetenueCaution_Contrats_ContratId",
                        column: x => x.ContratId,
                        principalTable: "Contrats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaiementsChargesBiens_ChargeBienId_DatePaiement",
                table: "PaiementsChargesBiens",
                columns: new[] { "ChargeBienId", "DatePaiement" });

            migrationBuilder.CreateIndex(
                name: "IX_RemboursementCaution_ContratId",
                table: "RemboursementCaution",
                column: "ContratId");

            migrationBuilder.CreateIndex(
                name: "IX_RetenueCaution_ContratId",
                table: "RetenueCaution",
                column: "ContratId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaiementsChargesBiens");

            migrationBuilder.DropTable(
                name: "RemboursementCaution");

            migrationBuilder.DropTable(
                name: "RetenueCaution");

            migrationBuilder.AddColumn<DateTime>(
                name: "DatePaiement",
                table: "ChargesBiens",
                type: "datetime",
                nullable: true);
        }
    }
}
