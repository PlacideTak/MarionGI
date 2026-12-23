using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterDeclarationBienFiscal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_ProprieteFonciere_Bien_Annee",
                table: "DeclarationsFiscales");

            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_Societe_Annee_Type",
                table: "DeclarationsFiscales");

            migrationBuilder.CreateTable(
                name: "DeclarationsBiensFiscaux",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeclarationFiscaleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BienImmobilierId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ValeurFiscaleBienId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MontantValeurRetenue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TypeValeurRetenue = table.Column<int>(type: "int", nullable: false),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeclarationsBiensFiscaux", x => x.Id);
                    table.CheckConstraint("CK_DeclarationsBiensFiscaux_MontantValeurRetenue", "[MontantValeurRetenue] > 0");
                    table.ForeignKey(
                        name: "FK_DeclarationsBiensFiscaux_BiensImmobiliers_BienImmobilierId",
                        column: x => x.BienImmobilierId,
                        principalTable: "BiensImmobiliers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeclarationsBiensFiscaux_DeclarationsFiscales_DeclarationFiscaleId",
                        column: x => x.DeclarationFiscaleId,
                        principalTable: "DeclarationsFiscales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeclarationsBiensFiscaux_ValeursFiscalesBiens_ValeurFiscaleBienId",
                        column: x => x.ValeurFiscaleBienId,
                        principalTable: "ValeursFiscalesBiens",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_BienImmobilierId",
                table: "DeclarationsFiscales",
                column: "BienImmobilierId");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_ProprieteFonciere_Societe_Annee",
                table: "DeclarationsFiscales",
                columns: new[] { "SocieteId", "AnneeFiscale", "TypeImpot" },
                unique: true,
                filter: "[EstSupprime] = 0 AND [TypeImpot] = 1 AND [BienImmobilierId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsBiensFiscaux_BienImmobilierId",
                table: "DeclarationsBiensFiscaux",
                column: "BienImmobilierId");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsBiensFiscaux_Declaration_Bien",
                table: "DeclarationsBiensFiscaux",
                columns: new[] { "DeclarationFiscaleId", "BienImmobilierId" },
                unique: true,
                filter: "[EstSupprime] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsBiensFiscaux_ValeurFiscaleBienId",
                table: "DeclarationsBiensFiscaux",
                column: "ValeurFiscaleBienId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DeclarationsBiensFiscaux");

            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_BienImmobilierId",
                table: "DeclarationsFiscales");

            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_ProprieteFonciere_Societe_Annee",
                table: "DeclarationsFiscales");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_ProprieteFonciere_Bien_Annee",
                table: "DeclarationsFiscales",
                columns: new[] { "BienImmobilierId", "AnneeFiscale" },
                unique: true,
                filter: "[EstSupprime] = 0 AND [TypeImpot] = 1 AND [BienImmobilierId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_Societe_Annee_Type",
                table: "DeclarationsFiscales",
                columns: new[] { "SocieteId", "AnneeFiscale", "TypeImpot" });
        }
    }
}
