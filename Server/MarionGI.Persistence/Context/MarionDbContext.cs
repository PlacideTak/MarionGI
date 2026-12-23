using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace MarionGI.Persistence.Context;

public class MarionDbContext : DbContext
{
    public MarionDbContext(DbContextOptions<MarionDbContext> options)
        : base(options)
    {
    }

    // ============================================================
    // 1. DbSets
    // ============================================================

    public DbSet<Utilisateur> Utilisateurs => Set<Utilisateur>();
    public DbSet<Societe> Societes => Set<Societe>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<BienImmobilier> BiensImmobiliers => Set<BienImmobilier>();
    public DbSet<UniteLocative> UnitesLocatives => Set<UniteLocative>();

    public DbSet<Contrat> Contrats => Set<Contrat>();
    public DbSet<Paiement> Paiements => Set<Paiement>();

    public DbSet<DemandeVisite> DemandesVisite => Set<DemandeVisite>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<JournalAudit> JournauxAudit => Set<JournalAudit>();

    public DbSet<TicketIncident> TicketsIncidents => Set<TicketIncident>();
    public DbSet<TicketIntervenant> TicketsIntervenants => Set<TicketIntervenant>();
    public DbSet<TicketPhoto> TicketsPhotos => Set<TicketPhoto>();
    public DbSet<Prestataire> Prestataires => Set<Prestataire>();

    public DbSet<TentativePaiement> TentativesPaiement => Set<TentativePaiement>();
    // Fiscalité

    public DbSet<DossierFiscal> DossiersFiscaux =>
        Set<DossierFiscal>();

    public DbSet<OptionDeductionFiscale> OptionsDeductionFiscales =>
        Set<OptionDeductionFiscale>();

    public DbSet<DeclarationChargeBien> DeclarationsChargesBiens =>
        Set<DeclarationChargeBien>();

    public DbSet<ChargeBien> ChargesBiens => Set<ChargeBien>();
    public DbSet<TrancheIRPP> TranchesIRPP => Set<TrancheIRPP>();
    public DbSet<ParametreFiscal> ParametresFiscaux => Set<ParametreFiscal>();
    public DbSet<RegimeFiscal> RegimesFiscaux => Set<RegimeFiscal>();
    public DbSet<ValeurFiscaleBien> ValeursFiscalesBiens =>
        Set<ValeurFiscaleBien>();

    public DbSet<DeclarationFiscale> DeclarationsFiscales =>
        Set<DeclarationFiscale>();

    public DbSet<DeclarationBienFiscal> DeclarationsBiensFiscaux =>
    Set<DeclarationBienFiscal>();

    public DbSet<NotificationEmail> NotificationsEmails =>
        Set<NotificationEmail>();

    public DbSet<HistoriqueStatutUniteLocative>
    HistoriquesStatutsUnitesLocatives => Set<HistoriqueStatutUniteLocative>();

    public DbSet<ReglementFiscal> ReglementsFiscaux
    => Set<ReglementFiscal>();

    public DbSet<PaiementChargeBien> PaiementsChargesBiens
        => Set<PaiementChargeBien>();

    public DbSet<RetenueCaution> RetenuesCaution
    => Set<RetenueCaution>();

    public DbSet<RemboursementCaution> RemboursementsCaution
        => Set<RemboursementCaution>();

    // ============================================================
    // 2. Conventions EF Core
    // ============================================================

    protected override void ConfigureConventions(
        ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder
            .Properties<DateTime>()
            .HaveColumnType("datetime");

        configurationBuilder
            .Properties<DateTime?>()
            .HaveColumnType("datetime");
    }

    // ============================================================
    // 3. Configuration du modèle
    // ============================================================

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ========================================================
        // 3.1. SOCIETE
        // ========================================================

        modelBuilder.Entity<Societe>(entity =>
        {
            entity.HasQueryFilter(s => !s.EstSupprime);

            entity.Property(s => s.Nom)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(s => s.NumeroEntreprise)
                .HasMaxLength(100);

            entity.Property(s => s.NumeroContribuable)
                .HasMaxLength(100);

            entity.Property(s => s.Adresse)
                .HasMaxLength(250);

            entity.Property(s => s.AdresseFiscale)
                .HasMaxLength(250);

            entity.Property(s => s.Ville)
                .HasMaxLength(100);

            entity.Property(s => s.Region)
                .HasMaxLength(100);

            entity.Property(s => s.Departement)
                .HasMaxLength(100);

            entity.Property(s => s.CodePostal)
                .HasMaxLength(20);

            entity.Property(s => s.Pays)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.CentreImpots)
                .HasMaxLength(200);

            entity.Property(s => s.ActivitePrincipale)
                .HasMaxLength(250);

            entity.Property(s => s.Telephone)
                .HasMaxLength(30);

            entity.Property(s => s.Email)
                .HasMaxLength(200);

            entity.Property(s => s.Actif)
                .HasDefaultValue(true);

            entity.HasMany(s => s.Utilisateurs)
                .WithOne(u => u.Societe)
                .HasForeignKey(u => u.SocieteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(s => s.BiensImmobiliers)
                .WithOne(b => b.Societe)
                .HasForeignKey(b => b.SocieteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(s => s.NumeroContribuable)
                .HasDatabaseName("IX_Societes_NumeroContribuable");
        });

        // ========================================================
        // 3.2. UTILISATEUR
        // ========================================================

        modelBuilder.Entity<Utilisateur>(entity =>
        {
            entity.HasQueryFilter(u => !u.EstSupprime);

            entity.Property(u => u.Nom)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.Prenom)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(u => u.Telephone)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(u => u.Email)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(u => u.MotDePasseHash)
                .IsRequired();

            entity.Property(u => u.OtpSecret)
                .HasMaxLength(500);

            entity.Property(u => u.Statut)
                .HasDefaultValue(true);

            entity.Property(u => u.TelephoneVerifie)
                .HasDefaultValue(false);

            entity.Property(u => u.TentativesConnexionEchouees)
                .HasDefaultValue(0);

            entity.HasIndex(u => new { u.SocieteId, u.Email })
                .IsUnique()
                .HasDatabaseName("IX_Utilisateurs_SocieteId_Email")
                .HasFilter("[EstSupprime] = 0");

            entity.HasIndex(u => new { u.SocieteId, u.Telephone })
                .IsUnique()
                .HasDatabaseName("IX_Utilisateurs_SocieteId_Telephone")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(u => u.Societe)
                .WithMany(s => s.Utilisateurs)
                .HasForeignKey(u => u.SocieteId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.3. REFRESH TOKEN
        // ========================================================

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasQueryFilter(r => !r.EstSupprime);

            entity.Property(r => r.Token)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(r => r.DateExpiration)
                .IsRequired();

            entity.Property(r => r.EstRevoque)
                .HasDefaultValue(false);

            entity.HasIndex(r => r.Token)
                .IsUnique()
                .HasDatabaseName("IX_RefreshTokens_Token");

            entity.HasOne(r => r.Utilisateur)
                .WithMany(u => u.RefreshTokens)
                .HasForeignKey(r => r.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.4. BIEN IMMOBILIER
        // ========================================================

        modelBuilder.Entity<BienImmobilier>(entity =>
        {
            entity.HasQueryFilter(b => !b.EstSupprime);

            entity.Property(b => b.Reference)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(b => b.Nom)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(b => b.Adresse)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(b => b.Ville)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(b => b.Quartier)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(b => b.Region).HasMaxLength(100);
            entity.Property(b => b.Departement).HasMaxLength(100);
            entity.Property(b => b.Arrondissement).HasMaxLength(100);
            entity.Property(b => b.NumeroTitreFoncier).HasMaxLength(100);
            entity.Property(b => b.NumeroLot).HasMaxLength(100);
            entity.Property(b => b.NumeroParcelle).HasMaxLength(100);
            entity.Property(b => b.ReferenceCadastrale).HasMaxLength(150);

            entity.Property(b => b.Superficie).HasPrecision(10, 2);
            entity.Property(b => b.ValeurAcquisition).HasPrecision(18, 2);
            entity.Property(b => b.ValeurEstimee).HasPrecision(18, 2);

            entity.Property(b => b.Type).IsRequired();
            entity.Property(b => b.StatutFoncier).IsRequired(false);

            entity.HasIndex(b => new { b.SocieteId, b.Reference })
                .IsUnique()
                .HasDatabaseName("IX_BiensImmobiliers_SocieteId_Reference")
                .HasFilter("[EstSupprime] = 0");

            entity.HasIndex(b => new { b.SocieteId, b.Nom })
                .IsUnique()
                .HasDatabaseName("IX_BiensImmobiliers_SocieteId_Nom")
                .HasFilter("[EstSupprime] = 0");

            entity.Property(b => b.Photos)
                .HasColumnType("nvarchar(max)")
                .HasConversion(
                    v => JsonSerializer.Serialize(
                        v,
                        (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(
                            v,
                            (JsonSerializerOptions?)null) ?? new List<string>());

            entity.HasOne(b => b.Societe)
                .WithMany(s => s.BiensImmobiliers)
                .HasForeignKey(b => b.SocieteId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(b => b.UnitesLocatives)
                .WithOne(u => u.BienImmobilier)
                .HasForeignKey(u => u.BienImmobilierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(b => b.Charges)
                .WithOne(c => c.BienImmobilier)
                .HasForeignKey(c => c.BienImmobilierId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.5. UNITE LOCATIVE
        // ========================================================

        modelBuilder.Entity<UniteLocative>(entity =>
        {
            entity.HasQueryFilter(u => !u.EstSupprime);

            entity.Property(u => u.Reference)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(u => u.Superficie).HasPrecision(10, 2);
            entity.Property(u => u.Loyer).HasPrecision(18, 2).IsRequired();
            entity.Property(u => u.ChargesLocativesMensuelles).HasPrecision(18, 2);
            entity.Property(u => u.MontantCaution).HasPrecision(18, 2);
            entity.Property(u => u.MotifExoneration).HasMaxLength(1000);

            entity.HasIndex(u => new { u.BienImmobilierId, u.Reference })
                .IsUnique()
                .HasDatabaseName("IX_UnitesLocatives_BienImmobilierId_Reference")
                .HasFilter("[EstSupprime] = 0");

            entity.Property(u => u.Photos)
                .HasColumnType("nvarchar(max)")
                .HasConversion(
                    v => JsonSerializer.Serialize(
                        v,
                        (JsonSerializerOptions?)null),
                    v => string.IsNullOrWhiteSpace(v)
                        ? new List<string>()
                        : JsonSerializer.Deserialize<List<string>>(
                            v,
                            (JsonSerializerOptions?)null) ?? new List<string>());

            entity.HasOne(u => u.BienImmobilier)
                .WithMany(b => b.UnitesLocatives)
                .HasForeignKey(u => u.BienImmobilierId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(u => u.Contrats)
                .WithOne(c => c.UniteLocative)
                .HasForeignKey(c => c.UniteLocativeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(u => u.DemandesVisite)
                .WithOne(d => d.UniteLocative)
                .HasForeignKey(d => d.UniteLocativeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(u => u.Charges)
                .WithOne(c => c.UniteLocative)
                .HasForeignKey(c => c.UniteLocativeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.6. CONTRAT
        // ========================================================

        modelBuilder.Entity<Contrat>(entity =>
        {
            entity.HasQueryFilter(c => !c.EstSupprime);

            entity.Property(c => c.Reference)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(c => c.Reference)
                .IsUnique()
                .HasDatabaseName("IX_Contrats_Reference")
                .HasFilter("[EstSupprime] = 0");

            entity.Property(c => c.DateDebut).IsRequired();
            entity.Property(c => c.DateFin).IsRequired();

            entity.Property(c => c.MontantLoyer)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(c => c.MontantCaution)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(c => c.MontantChargesLocatives).HasPrecision(18, 2);
            entity.Property(c => c.TauxRevisionLoyer).HasPrecision(9, 6);

            entity.Property(c => c.FrequencePaiement)
                .IsRequired()
                .HasDefaultValue(FrequencePaiement.Mensuel);

            entity.Property(c => c.DelaiJoursTolerance)
                .IsRequired()
                .HasDefaultValue(5);

            entity.Property(c => c.Statut)
             .IsRequired()
             .HasDefaultValue(StatutContrat.EnAttente);

            entity.Property(c => c.DateResiliation)
                .IsRequired(false);

            entity.Property(c => c.CheminDocumentContrat).HasMaxLength(1000);
            entity.Property(c => c.Observations).HasMaxLength(4000);

            entity.HasOne(c => c.UniteLocative)
                .WithMany(u => u.Contrats)
                .HasForeignKey(c => c.UniteLocativeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.Locataire)
                .WithMany(u => u.ContratsLocataire)
                .HasForeignKey(c => c.LocataireId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.7. PAIEMENT
        // ========================================================

        modelBuilder.Entity<Paiement>(entity =>
        {
            entity.HasQueryFilter(p => !p.EstSupprime);

            entity.Property(p => p.MontantDu)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(p => p.Montant)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(p => p.FraisTransaction)
                .HasPrecision(18, 2);

            entity.Property(p => p.DatePaiement)
                .IsRequired();

            // Nullable : les cautions et autres paiements
            // ne sont pas nécessairement associés à un mois de loyer.
            entity.Property(p => p.MoisLoyer)
                .HasColumnType("datetime")
                .IsRequired(false);

            entity.Property(p => p.ReferenceTransactionOperateur)
                .HasMaxLength(200);

            entity.Property(p => p.NumeroQuittance)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(p => p.MotifEchec)
                .HasMaxLength(1000);

            entity.Property(p => p.Observations)
                .HasMaxLength(2000);

            entity.Property(p => p.ModePaiement)
                .IsRequired();

            entity.Property(p => p.StatutTransaction)
                .IsRequired()
                .HasDefaultValue(StatutTransaction.EnAttente);

            // Index 1 : recherche générale par contrat.
            // Non unique.
            entity.HasIndex(p => p.ContratId)
                .HasDatabaseName("IX_Paiements_ContratId");

            // Index 2 : recherche par contrat et mois de loyer.
            // Non unique.
            entity.HasIndex(p => new
            {
                p.ContratId,
                p.MoisLoyer
            })
                .HasDatabaseName("IX_Paiements_ContratId_MoisLoyer");

            // Index 3 : paiements en attente uniquement.
            // Non unique et filtré.
            entity.HasIndex(p => new
            {
                p.ContratId,
                p.MoisLoyer
            })
                .HasDatabaseName("IX_Paiements_ContratId_MoisLoyer_EnAttente")
                .HasFilter(
                    "[EstSupprime] = 0 AND [StatutTransaction] = 1");

            // Numéro de quittance unique pour les paiements non supprimés.
            entity.HasIndex(p => p.NumeroQuittance)
                .IsUnique()
                .HasDatabaseName("IX_Paiements_NumeroQuittance")
                .HasFilter("[EstSupprime] = 0");

            // Référence opérateur unique lorsqu'elle est renseignée.
            entity.HasIndex(p => p.ReferenceTransactionOperateur)
                .IsUnique()
                .HasDatabaseName("IX_Paiements_ReferenceTransactionOperateur")
                .HasFilter(
                    "[EstSupprime] = 0 AND " +
                    "[ReferenceTransactionOperateur] IS NOT NULL");

            entity.HasOne(p => p.Contrat)
                .WithMany(c => c.Paiements)
                .HasForeignKey(p => p.ContratId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.8. CHARGE IMMOBILIERE
        // ========================================================

        modelBuilder.Entity<ChargeBien>(entity =>
        {
            entity.HasQueryFilter(c => !c.EstSupprime);

            entity.Property(c => c.TypeCharge)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(c => c.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(c => c.NomFournisseur)
                .HasMaxLength(200);

            entity.Property(c => c.NumeroContribuableFournisseur)
                .HasMaxLength(100);

            entity.Property(c => c.MontantTTC)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(c => c.MontantHT)
                .HasPrecision(18, 2);

            entity.Property(c => c.MontantTVA)
                .HasPrecision(18, 4);

            entity.Property(c => c.ReferenceFacture)
                .HasMaxLength(150);

            entity.Property(c => c.CheminJustificatif)
                .HasMaxLength(500);

            entity.Property(c => c.StatutDeductibilite)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(c => c.MontantDeductibleFiscalement)
                .HasPrecision(18, 4);

            entity.Property(c => c.JustificationNonDeductibilite)
                .HasMaxLength(1000);

            entity.Property(c => c.Observations)
                .HasMaxLength(2000);

            // Relation avec BienImmobilier
            entity.HasOne(c => c.BienImmobilier)
                .WithMany(b => b.Charges)
                .HasForeignKey(c => c.BienImmobilierId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // Relation facultative avec UniteLocative
            entity.HasOne(c => c.UniteLocative)
                .WithMany(u => u.Charges)
                .HasForeignKey(c => c.UniteLocativeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            // Relation avec les paiements
            entity.HasMany(c => c.Paiements)
                .WithOne(p => p.ChargeBien)
                .HasForeignKey(p => p.ChargeBienId)
                .OnDelete(DeleteBehavior.Restrict);

            // Index Bien immobilier
            entity.HasIndex(c => new
            {
                c.BienImmobilierId,
                c.DateDepense
            })
            .HasDatabaseName("IX_ChargesBiens_Bien_Date")
            .HasFilter("[EstSupprime] = 0");

            // Index Unité locative
            entity.HasIndex(c => new
            {
                c.UniteLocativeId,
                c.DateDepense
            })
            .HasDatabaseName("IX_ChargesBiens_Unite_Date")
            .HasFilter("[EstSupprime] = 0");

            entity.ToTable("ChargesBiens", table =>
            {
                table.HasCheckConstraint(
                    "CK_ChargesBiens_MontantTTC",
                    "[MontantTTC] > 0");

                table.HasCheckConstraint(
                    "CK_ChargesBiens_MontantHT",
                    "[MontantHT] IS NULL OR [MontantHT] >= 0");

                table.HasCheckConstraint(
                    "CK_ChargesBiens_MontantTVA",
                    "[MontantTVA] IS NULL OR [MontantTVA] >= 0");

                table.HasCheckConstraint(
                    "CK_ChargesBiens_MontantDeductible",
                    "[MontantDeductibleFiscalement] IS NULL OR " +
                    "([MontantDeductibleFiscalement] >= 0 AND " +
                    "[MontantDeductibleFiscalement] <= [MontantTTC])");
            });
        });

        modelBuilder.Entity<PaiementChargeBien>(entity =>
        {
            entity.ToTable("PaiementsChargesBiens", table =>
            {
                table.HasCheckConstraint(
                    "CK_PaiementsChargesBiens_MontantPaye",
                    "[MontantPaye] > 0");
            });

            entity.HasQueryFilter(p => !p.EstSupprime);

            entity.Property(p => p.MontantPaye)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(p => p.DatePaiement)
                .IsRequired();

            entity.Property(p => p.ModePaiement)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(p => p.ReferencePaiement)
                .HasMaxLength(150);

            entity.Property(p => p.CheminJustificatif)
                .HasMaxLength(1000);

            entity.Property(p => p.Observations)
                .HasMaxLength(2000);

            entity.HasIndex(p => new
            {
                p.ChargeBienId,
                p.DatePaiement
            })
                .HasDatabaseName(
                    "IX_PaiementsChargesBiens_ChargeBienId_DatePaiement");

            entity.HasOne(p => p.ChargeBien)
                .WithMany(c => c.Paiements)
                .HasForeignKey(p => p.ChargeBienId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // VALEUR FISCALE DU BIEN IMMOBILIER
        // ========================================================

        modelBuilder.Entity<ValeurFiscaleBien>(entity =>
        {
            entity.ToTable("ValeursFiscalesBiens", table =>
            {
                table.HasCheckConstraint(
                    "CK_ValeursFiscalesBiens_Montant",
                    "[Montant] > 0");

                table.HasCheckConstraint(
                    "CK_ValeursFiscalesBiens_Dates",
                    "[DateValidationOfficielle] IS NULL " +
                    "OR [DateValidationOfficielle] >= [DateEvaluation]");
            });

            entity.HasQueryFilter(v => !v.EstSupprime);

            entity.Property(v => v.Montant)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(v => v.TypeValeur)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(v => v.DateEvaluation).IsRequired();
            entity.Property(v => v.ReferenceJustificative).HasMaxLength(500);
            entity.Property(v => v.CheminJustificatif).HasMaxLength(1000);
            entity.Property(v => v.Observations).HasMaxLength(2000);

            entity.HasIndex(v => new
            {
                v.BienImmobilierId,
                v.AnneeFiscale,
                v.TypeValeur
            })
                .HasDatabaseName("IX_ValeursFiscalesBiens_Bien_Annee_Type");

            entity.HasOne(v => v.BienImmobilier)
                .WithMany(b => b.ValeursFiscales)
                .HasForeignKey(v => v.BienImmobilierId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.9. DEMANDE DE VISITE
        // ========================================================

        modelBuilder.Entity<DemandeVisite>(entity =>
        {
            entity.HasQueryFilter(d => !d.EstSupprime);

            entity.Property(d => d.NomProspect)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(d => d.TelephoneProspect)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(d => d.EmailProspect).HasMaxLength(200);
            entity.Property(d => d.Observations).HasMaxLength(1000);
            entity.Property(d => d.CommentaireInterne).HasMaxLength(2000);

            entity.Property(d => d.DateSouhaitee).IsRequired();

            entity.Property(d => d.Statut)
                .IsRequired()
                .HasDefaultValue(StatutDemandeVisite.EnAttente);

            entity.HasIndex(d => new { d.UniteLocativeId, d.DateSouhaitee })
                .HasDatabaseName("IX_DemandesVisite_UniteLocativeId_DateSouhaitee");

            entity.HasOne(d => d.UniteLocative)
                .WithMany(u => u.DemandesVisite)
                .HasForeignKey(d => d.UniteLocativeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.Agent)
                .WithMany()
                .HasForeignKey(d => d.AgentId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.10. NOTIFICATION
        // ========================================================

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasQueryFilter(n => !n.EstSupprime);

            entity.Property(n => n.Type)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(n => n.Message)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(n => n.Lu).HasDefaultValue(false);

            entity.HasOne(n => n.Utilisateur)
                .WithMany()
                .HasForeignKey(n => n.UtilisateurId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.11. JOURNAL D'AUDIT
        // ========================================================

        modelBuilder.Entity<JournalAudit>(entity =>
        {
            entity.Property(j => j.Action)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(j => j.Entite)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(j => j.EntiteId)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(j => j.DetailsJson)
                .HasColumnType("nvarchar(max)")
                .IsRequired();
        });

        // ========================================================
        // 3.12. TICKET INCIDENT
        // ========================================================

        modelBuilder.Entity<TicketIncident>(entity =>
        {
            entity.ToTable("TicketsIncidents");

            entity.HasQueryFilter(t => !t.EstSupprime);

            entity.Property(t => t.Reference)
                .HasMaxLength(50)
                .IsRequired();

            entity.HasIndex(t => t.Reference)
                .IsUnique()
                .HasDatabaseName("IX_TicketsIncidents_Reference")
                .HasFilter("[EstSupprime] = 0");

            entity.Property(t => t.ResultatReparation).HasMaxLength(4000);

            entity.Property(t => t.Description)
                .HasMaxLength(4000)
                .IsRequired();

            entity.Property(t => t.DateIncident).IsRequired();

            entity.Property(t => t.Priorite)
                .IsRequired()
                .HasDefaultValue(PrioriteIncident.Moyenne);

            entity.Property(t => t.Statut)
                .IsRequired()
                .HasDefaultValue(StatutIncident.Ouvert);

            entity.Property(t => t.CoutEstime).HasPrecision(18, 2);

            entity.Property(t => t.CoutTotal)
                .HasPrecision(18, 2)
                .HasDefaultValue(0m);

            entity.Property(t => t.ImputableA)
                .IsRequired()
                .HasDefaultValue(ImputabiliteIncident.Indeterminee);

            entity.Property(t => t.ValidationDevisRequise).HasDefaultValue(false);
            entity.Property(t => t.DevisValide).HasDefaultValue(false);

            entity.HasIndex(t => new { t.BienImmobilierId, t.Statut })
                .HasDatabaseName("IX_TicketsIncidents_BienImmobilierId_Statut");

            entity.HasIndex(t => new { t.UniteLocativeId, t.Statut })
                .HasDatabaseName("IX_TicketsIncidents_UniteLocativeId_Statut");

            entity.HasIndex(t => t.LocataireId)
                .HasDatabaseName("IX_TicketsIncidents_LocataireId");

            entity.HasIndex(t => t.DeclarantId)
                .HasDatabaseName("IX_TicketsIncidents_DeclarantId");

            entity.HasOne(t => t.BienImmobilier)
                .WithMany()
                .HasForeignKey(t => t.BienImmobilierId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.UniteLocative)
                .WithMany()
                .HasForeignKey(t => t.UniteLocativeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Locataire)
                .WithMany()
                .HasForeignKey(t => t.LocataireId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.Declarant)
                .WithMany()
                .HasForeignKey(t => t.DeclarantId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(t => t.ValideParUtilisateur)
                .WithMany()
                .HasForeignKey(t => t.ValideParUtilisateurId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(t => t.Photos)
                .WithOne(p => p.TicketIncident)
                .HasForeignKey(p => p.TicketIncidentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(t => t.Intervenants)
                .WithOne(i => i.TicketIncident)
                .HasForeignKey(i => i.TicketIncidentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.13. PRESTATAIRE
        // ========================================================

        modelBuilder.Entity<Prestataire>(entity =>
        {
            entity.HasQueryFilter(p => !p.EstSupprime);

            entity.Property(p => p.TypePrestataire)
                .IsRequired()
                .HasDefaultValue(TypePrestataire.PersonnePhysique);

            entity.Property(p => p.Nom)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(p => p.Prenom).HasMaxLength(150);
            entity.Property(p => p.NomEntreprise).HasMaxLength(200);

            entity.Property(p => p.Specialite)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(p => p.Telephone)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(p => p.Courriel).HasMaxLength(200);
            entity.Property(p => p.Adresse).HasMaxLength(250);
            entity.Property(p => p.Ville).HasMaxLength(100);
            entity.Property(p => p.NumeroContribuable).HasMaxLength(100);
            entity.Property(p => p.Observations).HasMaxLength(2000);

            entity.Property(p => p.Actif).HasDefaultValue(true);

            entity.HasIndex(p => new { p.SocieteId, p.Nom })
                .HasDatabaseName("IX_Prestataires_SocieteId_Nom")
                .HasFilter("[EstSupprime] = 0");

            entity.HasIndex(p => new { p.SocieteId, p.Specialite })
                .HasDatabaseName("IX_Prestataires_SocieteId_Specialite")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(p => p.Societe)
                .WithMany()
                .HasForeignKey(p => p.SocieteId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(p => p.Interventions)
                .WithOne(i => i.Prestataire)
                .HasForeignKey(i => i.PrestataireId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.14. TICKET INTERVENANT
        // ========================================================

        modelBuilder.Entity<TicketIntervenant>(entity =>
        {
            entity.HasQueryFilter(i => !i.EstSupprime);

            entity.Property(i => i.MontantDevis).HasPrecision(18, 2);
            entity.Property(i => i.MontantFacture).HasPrecision(18, 2);
            entity.Property(i => i.ReferenceDevis).HasMaxLength(100);
            entity.Property(i => i.ReferenceFacture).HasMaxLength(100);
            entity.Property(i => i.Observations).HasMaxLength(2000);

            entity.HasIndex(i => i.TicketIncidentId)
                .HasDatabaseName("IX_TicketsIntervenants_TicketIncidentId");

            entity.HasIndex(i => new { i.TicketIncidentId, i.PrestataireId })
                .IsUnique()
                .HasDatabaseName("IX_TicketsIntervenants_TicketIncidentId_PrestataireId")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(i => i.TicketIncident)
                .WithMany(t => t.Intervenants)
                .HasForeignKey(i => i.TicketIncidentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(i => i.Prestataire)
                .WithMany(p => p.Interventions)
                .HasForeignKey(i => i.PrestataireId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.15. TICKET PHOTO
        // ========================================================

        modelBuilder.Entity<TicketPhoto>(entity =>
        {
            entity.HasQueryFilter(p => !p.EstSupprime);

            entity.Property(p => p.UrlPhoto)
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(p => p.NomFichier).HasMaxLength(255);
            entity.Property(p => p.Description).HasMaxLength(1000);

            entity.Property(p => p.Type).IsRequired();

            entity.Property(p => p.DateAjout)
                .IsRequired()
                .HasDefaultValueSql("GETUTCDATE()");

            entity.HasIndex(p => new { p.TicketIncidentId, p.DateAjout })
                .HasDatabaseName("IX_TicketsPhotos_TicketIncidentId_DateAjout");

            entity.HasOne(p => p.TicketIncident)
                .WithMany(t => t.Photos)
                .HasForeignKey(p => p.TicketIncidentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne<Utilisateur>()
                .WithMany()
                .HasForeignKey(p => p.AjouteParUtilisateurId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.16. TRANCHE IRPP
        // ========================================================

        modelBuilder.Entity<TrancheIRPP>(entity =>
        {
            entity.ToTable("TranchesIRPP");

            entity.HasQueryFilter(t => !t.EstSupprime);

            entity.Property(t => t.SeuilMin)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(t => t.SeuilMax).HasPrecision(18, 2);

            entity.Property(t => t.Taux)
                .HasPrecision(9, 6)
                .IsRequired();

            entity.Property(t => t.OrdreTranche).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(500);
            entity.Property(t => t.ReferenceLegale).HasMaxLength(500);

            entity.HasIndex(t => new { t.AnneeFiscale, t.OrdreTranche })
                .IsUnique()
                .HasDatabaseName("IX_TranchesIRPP_AnneeFiscale_OrdreTranche")
                .HasFilter("[EstSupprime] = 0");
        });

        // ========================================================
        // 3.17. PARAMETRE FISCAL
        // ========================================================

        modelBuilder.Entity<ParametreFiscal>(entity =>
        {
            entity.HasQueryFilter(p => !p.EstSupprime);

            entity.Property(p => p.CodeRegle)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(p => p.Valeur).HasPrecision(18, 4);

            entity.Property(p => p.TypeImpot)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(p => p.TypeParametre)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(p => p.ReferenceLegale).HasMaxLength(500);
            entity.Property(p => p.ConditionsApplication).HasMaxLength(2000);

            entity.HasIndex(p => new
            {
                p.AnneeFiscale,
                p.CodeRegle,
                p.RegimeFiscalId
            })
                .HasDatabaseName("IX_ParametresFiscaux_Annee_Code_Regime")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(p => p.RegimeFiscal)
                .WithMany(r => r.ParametresFiscaux)
                .HasForeignKey(p => p.RegimeFiscalId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable("ParametresFiscaux", table =>
            {
                table.HasCheckConstraint(
                    "CK_ParametresFiscaux_DatesValidite",
                    "[DateFinValidite] IS NULL OR " +
                    "[DateFinValidite] >= [DateDebutValidite]");
            });
        });

        // ========================================================
        // 3.18. DECLARATION FISCALE
        // ========================================================

        modelBuilder.Entity<DeclarationFiscale>(entity =>
        {
            entity.ToTable("DeclarationsFiscales");

            entity.HasQueryFilter(d => !d.EstSupprime);

            entity.Property(d => d.TypeImpot)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(d => d.Statut)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(d => d.BaseImposable)
                .HasPrecision(18, 2);

            entity.Property(d => d.MontantImpot)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(d => d.ReferenceDeclaration)
                .HasMaxLength(200);

            entity.Property(d => d.Observations)
                .HasMaxLength(2000);

            // Index non unique : recherche des déclarations par société,
            // année fiscale et type d'impôt.
            entity.HasIndex(d => new
            {
                d.SocieteId,
                d.AnneeFiscale,
                d.TypeImpot
            })
            .HasDatabaseName("IX_DeclarationsFiscales_Societe_Annee_Type");

            // Index unique : une seule déclaration globale de revenus
            // fonciers par société et par année fiscale.
            entity.HasIndex(
                d => new { d.SocieteId, d.AnneeFiscale },
                "IX_DeclarationsFiscales_RevenusFonciers_Societe_Annee")
                .IsUnique()
                .HasFilter(
                    $"[EstSupprime] = 0 AND " +
                    $"[TypeImpot] = {(int)TypeImpotFiscal.RevenusFonciers} AND " +
                    "[BienImmobilierId] IS NULL");

            // Index unique : une seule déclaration globale de propriété
            // foncière par société et par année fiscale.
            entity.HasIndex(
                d => new { d.SocieteId, d.AnneeFiscale },
                "IX_DeclarationsFiscales_ProprieteFonciere_Societe_Annee")
                .IsUnique()
                .HasFilter(
                    $"[EstSupprime] = 0 AND " +
                    $"[TypeImpot] = {(int)TypeImpotFiscal.ProprieteFonciere} AND " +
                    "[BienImmobilierId] IS NULL");

            entity.Property(d => d.StatutVerification)
                .HasConversion<int>()
                .IsRequired()
                .HasDefaultValue(
                    StatutVerificationDeclarationFiscale.NonSoumise);

            entity.Property(d => d.MotifRejet)
                .HasMaxLength(2000);

            entity.HasOne(d => d.Societe)
                .WithMany(s => s.DeclarationsFiscales)
                .HasForeignKey(d => d.SocieteId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.BienImmobilier)
                .WithMany(b => b.DeclarationsFiscales)
                .HasForeignKey(d => d.BienImmobilierId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(d => d.ModeDeduction)
                .HasConversion<int>();

            entity.Property(d => d.TotalLoyersBruts)
                .HasPrecision(18, 2);

            entity.Property(d => d.ChargesForfaitaires)
                .HasPrecision(18, 2);

            entity.Property(d => d.ChargesReellesDeclarees)
                .HasPrecision(18, 2);

            entity.Property(d => d.ChargesReellesAdmissibles)
                .HasPrecision(18, 2);

            entity.Property(d => d.RevenuNetFoncier)
                .HasPrecision(18, 2);

            entity.Property(d => d.AcomptesVerses)
                .HasPrecision(18, 2);

            entity.Property(d => d.SoldeImpot)
                .HasPrecision(18, 2);

            // Traçabilité des paramètres fiscaux appliqués.

            entity.Property(d => d.TauxImpotApplique)
                .HasPrecision(18, 4);

            entity.Property(d => d.TauxCac)
                .HasPrecision(18, 4);

            entity.Property(d => d.CodeRegleTauxImpot)
                .HasMaxLength(100);

            entity.Property(d => d.ReferenceLegaleTauxImpot)
                .HasMaxLength(500);

            entity.Property(d => d.CodeRegleTauxCac)
                .HasMaxLength(100);

            entity.Property(d => d.ReferenceLegaleTauxCac)
                .HasMaxLength(500);

            entity.HasOne(d => d.OptionDeductionFiscale)
                .WithMany()
                .HasForeignKey(d => d.OptionDeductionFiscaleId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });




        modelBuilder.Entity<DeclarationBienFiscal>(entity =>
        {
            entity.ToTable("DeclarationsBiensFiscaux", table =>
            {
                table.HasCheckConstraint(
                    "CK_DeclarationsBiensFiscaux_MontantValeurRetenue",
                    "[MontantValeurRetenue] > 0");
            });

            entity.HasQueryFilter(d => !d.EstSupprime);

            entity.Property(d => d.MontantValeurRetenue)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(d => d.TypeValeurRetenue)
                .HasConversion<int>()
                .IsRequired();

            // Un même bien ne peut être comptabilisé deux fois
            // dans une même déclaration.
            entity.HasIndex(d => new
            {
                d.DeclarationFiscaleId,
                d.BienImmobilierId
            })
            .IsUnique()
            .HasDatabaseName("IX_DeclarationsBiensFiscaux_Declaration_Bien")
            .HasFilter("[EstSupprime] = 0");

            entity.HasOne(d => d.DeclarationFiscale)
                .WithMany(d => d.BiensRetenus)
                .HasForeignKey(d => d.DeclarationFiscaleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.BienImmobilier)
                .WithMany()
                .HasForeignKey(d => d.BienImmobilierId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.ValeurFiscaleBien)
                .WithMany()
                .HasForeignKey(d => d.ValeurFiscaleBienId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.19. REGIME FISCAL
        // ========================================================

        modelBuilder.Entity<RegimeFiscal>(entity =>
        {
            entity.HasQueryFilter(r => !r.EstSupprime);

            entity.Property(r => r.Code)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(r => r.Libelle)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(r => r.Description)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(r => r.ReferenceLegale).HasMaxLength(500);
            entity.Property(r => r.EstActif).HasDefaultValue(true);

            entity.HasIndex(r => r.Code)
                .IsUnique()
                .HasDatabaseName("IX_RegimesFiscaux_Code")
                .HasFilter("[EstSupprime] = 0");

            entity.HasMany(r => r.ParametresFiscaux)
                .WithOne(p => p.RegimeFiscal)
                .HasForeignKey(p => p.RegimeFiscalId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.20. OPTION DE DEDUCTION FISCALE
        // ========================================================

        modelBuilder.Entity<OptionDeductionFiscale>(entity =>
        {
            entity.ToTable("OptionsDeductionFiscales");

            entity.HasQueryFilter(o => !o.EstSupprime);

            entity.Property(o => o.ModeDeduction)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(o => o.Observations).HasMaxLength(2000);
            entity.Property(o => o.EstVerrouillee).HasDefaultValue(false);

            entity.HasIndex(o => new { o.SocieteId, o.AnneeFiscale })
                .IsUnique()
                .HasDatabaseName("IX_OptionsDeductionFiscales_Societe_Annee")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(o => o.Societe)
                .WithMany()
                .HasForeignKey(o => o.SocieteId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.21. DECLARATION CHARGE BIEN
        // ========================================================

        modelBuilder.Entity<DeclarationChargeBien>(entity =>
        {
            entity.ToTable("DeclarationsChargesBiens");

            entity.HasQueryFilter(d => !d.EstSupprime);

            entity.Property(d => d.DescriptionCharge)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(d => d.MontantTTC)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(d => d.MontantRetenu)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(d => d.StatutDeductibilite)
                .HasConversion<int>()
                .IsRequired();

            entity.HasIndex(d => new
            {
                d.DeclarationFiscaleId,
                d.ChargeBienId
            })
                .IsUnique()
                .HasDatabaseName("IX_DeclarationsChargesBiens_Declaration_Charge")
                .HasFilter("[EstSupprime] = 0");

            entity.HasOne(d => d.DeclarationFiscale)
                .WithMany(f => f.ChargesRetenues)
                .HasForeignKey(d => d.DeclarationFiscaleId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.ChargeBien)
                .WithMany()
                .HasForeignKey(d => d.ChargeBienId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.22. DOSSIER FISCAL
        // ========================================================
        modelBuilder.Entity<DossierFiscal>(entity =>
        {
            entity.ToTable("DossiersFiscaux");

            entity.HasQueryFilter(d => !d.EstSupprime);

            entity.Property(d => d.Statut)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(d => d.DateOuverture)
                .IsRequired();

            entity.HasIndex(d => new
            {
                d.SocieteId,
                d.AnneeFiscale
            })
            .IsUnique()
            .HasDatabaseName("IX_DossiersFiscaux_Societe_Annee")
            .HasFilter("[EstSupprime] = 0");

            entity.HasOne(d => d.Societe)
                .WithMany(s => s.DossiersFiscaux)
                .HasForeignKey(d => d.SocieteId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(d => d.DeclarationsFiscales)
                .WithOne(f => f.DossierFiscal)
                .HasForeignKey(f => f.DossierFiscalId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });


        // ========================================================
        // 3.22. NOTIFICATION EMAIL
        // ========================================================

        modelBuilder.Entity<NotificationEmail>(entity =>
        {
            entity.ToTable("NotificationsEmails");

            entity.HasQueryFilter(n => !n.EstSupprime);

            entity.Property(n => n.EmailDestinataire)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(n => n.NomDestinataire)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(n => n.Sujet)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(n => n.Statut)
                .HasConversion<int>()
                .IsRequired()
                .HasDefaultValue(StatutNotificationEmail.EnAttente);

            entity.Property(n => n.NombreTentatives)
                .IsRequired()
                .HasDefaultValue(0);

            entity.Property(n => n.DateProchaineTentative)
                .IsRequired();

            entity.Property(n => n.DerniereErreur)
                .HasMaxLength(2000);

            // Un seul courriel de confirmation de paiement
            // par paiement.
            entity.HasIndex(n => n.PaiementId)
                .IsUnique()
                .HasDatabaseName(
                    "IX_NotificationsEmails_PaiementId");

            entity.HasIndex(n => new
            {
                n.Statut,
                n.DateProchaineTentative
            })
                .HasDatabaseName(
                    "IX_NotificationsEmails_Statut_DateProchaineTentative");

            entity.HasOne(n => n.Paiement)
                .WithMany()
                .HasForeignKey(n => n.PaiementId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 3.23. TENTATIVE PAIEMENT
        // ========================================================

        modelBuilder.Entity<TentativePaiement>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.HasOne(t => t.Paiement)
                .WithMany(p => p.Tentatives)
                .HasForeignKey(t => t.PaiementId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(t => t.ReferenceExterne)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(t => t.TransIdFapshi)
                .HasMaxLength(150);

            entity.Property(t => t.MotifEchec)
                .HasMaxLength(500);

            entity.HasIndex(t => t.ReferenceExterne)
                .IsUnique();

            entity.Property(t => t.Telephone)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(t => t.ModePaiement)
                .IsRequired();

            entity.HasIndex(t => t.TransIdFapshi)
                .IsUnique()
                .HasFilter("[TransIdFapshi] IS NOT NULL");

            // Un seul essai actif (EnAttente) par paiement.
            entity.HasIndex(t => t.PaiementId)
                .IsUnique()
                .HasDatabaseName("IX_TentativesPaiement_PaiementId_EnAttente")
                .HasFilter("[EstSupprime] = 0 AND [Statut] = 1");
        });


        // ========================================================
        // 3.24. HISTORIQUE STATUT UNITE LOCATIVE
        // ========================================================
        modelBuilder.Entity<HistoriqueStatutUniteLocative>(entity =>
        {
            entity.HasQueryFilter(h => !h.EstSupprime);

            entity.Property(h => h.DateChangement)
                .IsRequired();

            entity.Property(h => h.Observations)
                .HasMaxLength(2000);

            entity.HasOne(h => h.UniteLocative)
                .WithMany(u => u.HistoriquesStatuts)
                .HasForeignKey(h => h.UniteLocativeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(h => new
            {
                h.UniteLocativeId,
                h.DateChangement
            })
            .HasDatabaseName(
                "IX_HistoriquesStatutsUnitesLocatives_Unite_DateChangement");
        });



        modelBuilder.Entity<ReglementFiscal>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.Montant)
                .HasPrecision(18, 2);

            entity.Property(r => r.ReferencePaiement)
                .HasMaxLength(150);

            entity.Property(r => r.ReferenceQuittance)
                .HasMaxLength(150);

            entity.Property(r => r.CheminJustificatif)
                .HasMaxLength(500);

            entity.HasOne(r => r.DeclarationFiscale)
                .WithMany(d => d.Reglements)
                .HasForeignKey(r => r.DeclarationFiscaleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Une référence de paiement ne peut être utilisée
            // qu'une seule fois pour une même déclaration.
            entity.HasIndex(r => new
            {
                r.DeclarationFiscaleId,
                r.ReferencePaiement
            })
                .IsUnique()
                .HasDatabaseName("IX_ReglementsFiscaux_Declaration_Reference")
                .HasFilter(
                    "[ReferencePaiement] IS NOT NULL AND [EstSupprime] = 0");
        });


        modelBuilder.Entity<RetenueCaution>(entity =>
        {
            entity.ToTable("RetenueCaution", table =>
            {
                table.HasCheckConstraint(
                    "CK_RetenuesCaution_MontantRetenu",
                    "[MontantRetenu] > 0");
            });

            entity.HasQueryFilter(r => !r.EstSupprime);

            entity.Property(r => r.MontantRetenu)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(r => r.DateRetenue)
                .IsRequired();

            entity.Property(r => r.Motif)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(r => r.Description)
                .HasMaxLength(2000);

            entity.Property(r => r.CheminJustificatif)
                .HasMaxLength(1000);

            entity.Property(r => r.Observations)
                .HasMaxLength(2000);

            entity.HasIndex(r => r.ContratId)
                .HasDatabaseName("IX_RetenuesCaution_ContratId");

            entity.HasOne(r => r.Contrat)
                .WithMany(c => c.RetenuesCaution)
                .HasForeignKey(r => r.ContratId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<RemboursementCaution>(entity =>
        {
            entity.ToTable("RemboursementCaution", table =>
            {
                table.HasCheckConstraint(
                    "CK_RemboursementsCaution_MontantRembourse",
                    "[MontantRembourse] > 0");
            });

            entity.HasQueryFilter(r => !r.EstSupprime);

            entity.Property(r => r.MontantRembourse)
                .HasPrecision(18, 2)
                .IsRequired();

            entity.Property(r => r.DateRemboursement)
                .IsRequired();

            entity.Property(r => r.ModePaiement)
                .HasConversion<int>()
                .IsRequired();

            entity.Property(r => r.ReferencePaiement)
                .HasMaxLength(150);

            entity.Property(r => r.CheminJustificatif)
                .HasMaxLength(1000);

            entity.Property(r => r.Observations)
                .HasMaxLength(2000);

            entity.HasIndex(r => r.ContratId)
                .HasDatabaseName("IX_RemboursementsCaution_ContratId");

            entity.HasOne(r => r.Contrat)
                .WithMany(c => c.RemboursementsCaution)
                .HasForeignKey(r => r.ContratId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ========================================================
        // 4. COMPORTEMENT GLOBAL DES CLES ETRANGERES
        // ========================================================
        // Désactive les suppressions en cascade.
        // Les suppressions logiques restent gérées par l'application.
        // ========================================================

        foreach (var foreignKey in modelBuilder.Model
                     .GetEntityTypes()
                     .SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
