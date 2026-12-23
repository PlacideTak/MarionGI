using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarionGI.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjouterTraceParametresFiscauxDeclaration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChargesBiens_BienImmobilierId_DateDepense",
                table: "ChargesBiens");

            migrationBuilder.DropIndex(
                name: "IX_ChargesBiens_UniteLocativeId",
                table: "ChargesBiens");

            migrationBuilder.RenameIndex(
                name: "IX_RetenueCaution_ContratId",
                table: "RetenueCaution",
                newName: "IX_RetenuesCaution_ContratId");

            migrationBuilder.RenameIndex(
                name: "IX_RemboursementCaution_ContratId",
                table: "RemboursementCaution",
                newName: "IX_RemboursementsCaution_ContratId");

            migrationBuilder.AlterColumn<string>(
                name: "Observations",
                table: "RetenueCaution",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Motif",
                table: "RetenueCaution",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "RetenueCaution",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "RetenueCaution",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferencePaiement",
                table: "RemboursementCaution",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Observations",
                table: "RemboursementCaution",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "RemboursementCaution",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "TauxCac",
                table: "DeclarationsFiscales",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeRegleTauxCac",
                table: "DeclarationsFiscales",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodeRegleTauxImpot",
                table: "DeclarationsFiscales",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceLegaleTauxCac",
                table: "DeclarationsFiscales",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReferenceLegaleTauxImpot",
                table: "DeclarationsFiscales",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "TauxImpotApplique",
                table: "DeclarationsFiscales",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "StatutDeductibilite",
                table: "ChargesBiens",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 0);

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceFacture",
                table: "ChargesBiens",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MontantTVA",
                table: "ChargesBiens",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MontantDeductibleFiscalement",
                table: "ChargesBiens",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "ChargesBiens",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "ChargesBiens",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_RetenuesCaution_MontantRetenu",
                table: "RetenueCaution",
                sql: "[MontantRetenu] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RemboursementsCaution_MontantRembourse",
                table: "RemboursementCaution",
                sql: "[MontantRembourse] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_ChargesBiens_Bien_Date",
                table: "ChargesBiens",
                columns: new[] { "BienImmobilierId", "DateDepense" },
                filter: "[EstSupprime] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_ChargesBiens_Unite_Date",
                table: "ChargesBiens",
                columns: new[] { "UniteLocativeId", "DateDepense" },
                filter: "[EstSupprime] = 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChargesBiens_MontantDeductible",
                table: "ChargesBiens",
                sql: "[MontantDeductibleFiscalement] IS NULL OR ([MontantDeductibleFiscalement] >= 0 AND [MontantDeductibleFiscalement] <= [MontantTTC])");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChargesBiens_MontantHT",
                table: "ChargesBiens",
                sql: "[MontantHT] IS NULL OR [MontantHT] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChargesBiens_MontantTTC",
                table: "ChargesBiens",
                sql: "[MontantTTC] > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ChargesBiens_MontantTVA",
                table: "ChargesBiens",
                sql: "[MontantTVA] IS NULL OR [MontantTVA] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_RetenuesCaution_MontantRetenu",
                table: "RetenueCaution");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RemboursementsCaution_MontantRembourse",
                table: "RemboursementCaution");

            migrationBuilder.DropIndex(
                name: "IX_ChargesBiens_Bien_Date",
                table: "ChargesBiens");

            migrationBuilder.DropIndex(
                name: "IX_ChargesBiens_Unite_Date",
                table: "ChargesBiens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChargesBiens_MontantDeductible",
                table: "ChargesBiens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChargesBiens_MontantHT",
                table: "ChargesBiens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChargesBiens_MontantTTC",
                table: "ChargesBiens");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ChargesBiens_MontantTVA",
                table: "ChargesBiens");

            migrationBuilder.DropColumn(
                name: "CodeRegleTauxCac",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "CodeRegleTauxImpot",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "ReferenceLegaleTauxCac",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "ReferenceLegaleTauxImpot",
                table: "DeclarationsFiscales");

            migrationBuilder.DropColumn(
                name: "TauxImpotApplique",
                table: "DeclarationsFiscales");

            migrationBuilder.RenameIndex(
                name: "IX_RetenuesCaution_ContratId",
                table: "RetenueCaution",
                newName: "IX_RetenueCaution_ContratId");

            migrationBuilder.RenameIndex(
                name: "IX_RemboursementsCaution_ContratId",
                table: "RemboursementCaution",
                newName: "IX_RemboursementCaution_ContratId");

            migrationBuilder.AlterColumn<string>(
                name: "Observations",
                table: "RetenueCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Motif",
                table: "RetenueCaution",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "RetenueCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "RetenueCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "ReferencePaiement",
                table: "RemboursementCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Observations",
                table: "RemboursementCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "RemboursementCaution",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "TauxCac",
                table: "DeclarationsFiscales",
                type: "decimal(18,2)",
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "StatutDeductibilite",
                table: "ChargesBiens",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AlterColumn<string>(
                name: "ReferenceFacture",
                table: "ChargesBiens",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(150)",
                oldMaxLength: 150,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MontantTVA",
                table: "ChargesBiens",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "MontantDeductibleFiscalement",
                table: "ChargesBiens",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "ChargesBiens",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.AlterColumn<string>(
                name: "CheminJustificatif",
                table: "ChargesBiens",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChargesBiens_BienImmobilierId_DateDepense",
                table: "ChargesBiens",
                columns: new[] { "BienImmobilierId", "DateDepense" });

            migrationBuilder.CreateIndex(
                name: "IX_ChargesBiens_UniteLocativeId",
                table: "ChargesBiens",
                column: "UniteLocativeId");
        }
    }
}
