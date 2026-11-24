using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterNotificationsEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotificationsEmails",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaiementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EmailDestinataire = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NomDestinataire = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Sujet = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Statut = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    NombreTentatives = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    DateProchaineTentative = table.Column<DateTime>(type: "datetime", nullable: false),
                    DateDerniereTentative = table.Column<DateTime>(type: "datetime", nullable: true),
                    DatePriseEnCharge = table.Column<DateTime>(type: "datetime", nullable: true),
                    DateEnvoi = table.Column<DateTime>(type: "datetime", nullable: true),
                    DerniereErreur = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DateCreation = table.Column<DateTime>(type: "datetime", nullable: false),
                    EstSupprime = table.Column<bool>(type: "bit", nullable: false),
                    DateSuppression = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationsEmails", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NotificationsEmails_Paiements_PaiementId",
                        column: x => x.PaiementId,
                        principalTable: "Paiements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationsEmails_PaiementId",
                table: "NotificationsEmails",
                column: "PaiementId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationsEmails_Statut_DateProchaineTentative",
                table: "NotificationsEmails",
                columns: new[] { "Statut", "DateProchaineTentative" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificationsEmails");
        }
    }
}
