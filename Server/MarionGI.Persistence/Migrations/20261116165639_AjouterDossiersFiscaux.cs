
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    public partial class AjouterDossiersFiscaux : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Création de la table des dossiers fiscaux.
            migrationBuilder.CreateTable(
                name: "DossiersFiscaux",
                columns: table => new
                {
                    Id = table.Column<Guid>(
                        type: "uniqueidentifier",
                        nullable: false),

                    SocieteId = table.Column<Guid>(
                        type: "uniqueidentifier",
                        nullable: false),

                    AnneeFiscale = table.Column<int>(
                        type: "int",
                        nullable: false),

                    DateOuverture = table.Column<DateTime>(
                        type: "datetime",
                        nullable: false),

                    DateCloture = table.Column<DateTime>(
                        type: "datetime",
                        nullable: true),

                    Statut = table.Column<int>(
                        type: "int",
                        nullable: false),

                    DateCreation = table.Column<DateTime>(
                        type: "datetime",
                        nullable: false),

                    EstSupprime = table.Column<bool>(
                        type: "bit",
                        nullable: false),

                    DateSuppression = table.Column<DateTime>(
                        type: "datetime",
                        nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_DossiersFiscaux",
                        x => x.Id);

                    table.ForeignKey(
                        name: "FK_DossiersFiscaux_Societes_SocieteId",
                        column: x => x.SocieteId,
                        principalTable: "Societes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // 2. Ajout temporaire de la colonne nullable.
            migrationBuilder.AddColumn<Guid>(
                name: "DossierFiscalId",
                table: "DeclarationsFiscales",
                type: "uniqueidentifier",
                nullable: true);

            // 3. Création des dossiers historiques.
            // On prend toutes les déclarations, y compris celles
            // supprimées logiquement.
            migrationBuilder.Sql(
                """
                INSERT INTO DossiersFiscaux
                (
                    Id,
                    SocieteId,
                    AnneeFiscale,
                    DateOuverture,
                    DateCloture,
                    Statut,
                    DateCreation,
                    EstSupprime,
                    DateSuppression
                )
                SELECT
                    NEWID(),
                    SocieteId,
                    AnneeFiscale,
                    MIN(DateCreation),
                    NULL,
                    1,
                    MIN(DateCreation),
                    0,
                    NULL
                FROM DeclarationsFiscales
                GROUP BY SocieteId, AnneeFiscale;
                """);

            // 4. Rattachement des déclarations à leur dossier.
            migrationBuilder.Sql(
                """
                UPDATE declaration
                SET DossierFiscalId = dossier.Id
                FROM DeclarationsFiscales AS declaration
                INNER JOIN DossiersFiscaux AS dossier
                    ON dossier.SocieteId = declaration.SocieteId
                    AND dossier.AnneeFiscale = declaration.AnneeFiscale;
                """);

            // 5. La colonne devient obligatoire après le rattachement.
            migrationBuilder.AlterColumn<Guid>(
                name: "DossierFiscalId",
                table: "DeclarationsFiscales",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            // 6. Index sur la clé étrangère des déclarations.
            migrationBuilder.CreateIndex(
                name: "IX_DeclarationsFiscales_DossierFiscalId",
                table: "DeclarationsFiscales",
                column: "DossierFiscalId");

            // 7. Un seul dossier actif par société et année.
            migrationBuilder.CreateIndex(
                name: "IX_DossiersFiscaux_Societe_Annee",
                table: "DossiersFiscaux",
                columns: new[]
                {
                    "SocieteId",
                    "AnneeFiscale"
                },
                unique: true,
                filter: "[EstSupprime] = 0");

            // 8. Clé étrangère des déclarations vers les dossiers.
            migrationBuilder.AddForeignKey(
                name: "FK_DeclarationsFiscales_DossiersFiscaux_DossierFiscalId",
                table: "DeclarationsFiscales",
                column: "DossierFiscalId",
                principalTable: "DossiersFiscaux",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeclarationsFiscales_DossiersFiscaux_DossierFiscalId",
                table: "DeclarationsFiscales");

            migrationBuilder.DropIndex(
                name: "IX_DeclarationsFiscales_DossierFiscalId",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "DossierFiscalId",
                table: "DeclarationsFiscales");

            migrationBuilder.DropTable(
                name: "DossiersFiscaux");
        }
    }
}
