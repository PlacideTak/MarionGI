using MarionGI.Application.Dtos.Rapports;
using MarionGI.Application.Interfaces.Rapports;
using MarionGI.Domain.Entities;
using MarionGI.Domain.Enums;

namespace MarionGI.Infrastructure.Services;

public class RapportPatrimoineService : IRapportPatrimoineService
{
    private readonly IRapportPatrimoineRepository _repository;

    public RapportPatrimoineService(
        IRapportPatrimoineRepository repository)
    {
        _repository = repository;
    }

    public async Task<RapportPatrimoineDto> GenererRapportAsync(
        Guid societeId,
        CancellationToken cancellationToken = default)
    {
        if (societeId == Guid.Empty)
            throw new ArgumentException(
                "L'identifiant de la société est obligatoire.",
                nameof(societeId));

        var dateReference = DateTime.Today;

        var biens = await _repository
            .GetBiensAvecUnitesEtContratsAsync(
                societeId,
                cancellationToken);

        var rapport = new RapportPatrimoineDto
        {
            DateReference = dateReference
        };

        var synthese = rapport.Synthese;

        synthese.NombreBiens = biens.Count;

        foreach (var bien in biens)
        {
            var bienDto = ConstruireBienDto(
                bien,
                dateReference);

            rapport.Biens.Add(bienDto);

            // ----------------------------------------------------
            // Synthèse des unités
            // ----------------------------------------------------

            synthese.NombreUnites += bienDto.NombreUnites;
            synthese.NombreLouees += bienDto.NombreLouees;
            synthese.NombreDisponibles += bienDto.NombreDisponibles;
            synthese.NombreReservees += bienDto.NombreReservees;
            synthese.NombreEnTravaux += bienDto.NombreEnTravaux;

            synthese.TotalLoyersMensuels +=
                bienDto.TotalLoyersMensuels;

            synthese.TotalChargesMensuelles +=
                bienDto.TotalChargesMensuelles;

            synthese.TotalCautions +=
                bienDto.TotalCautions;

            synthese.TotalLoyersPotentiels +=
                bienDto.TotalLoyersPotentiels;

            synthese.TotalChargesPotentielles +=
                bienDto.TotalChargesPotentielles;

            // ----------------------------------------------------
            // Synthèse des contrats
            // ----------------------------------------------------

            foreach (var unite in bien.UnitesLocatives)
            {
                var contrats = unite.Contrats ?? [];

                synthese.NombreContratsActifs += contrats.Count(c =>
                    EstContratActif(c, dateReference));

                synthese.NombreContratsExpires += contrats.Count(c =>
                    c.Statut == StatutContrat.Expire);

                synthese.NombreContratsResilies += contrats.Count(c =>
                    c.Statut == StatutContrat.Resilie);

                synthese.NombreContratsEnAttente += contrats.Count(c =>
                    c.Statut == StatutContrat.EnAttente);

                if (contrats.Count == 0)
                    synthese.NombreSansHistorique++;
            }
        }

        // Taux d'occupation basé sur les contrats réellement actifs.
        synthese.TauxOccupation = CalculerTauxOccupation(
            synthese.NombreLouees,
            synthese.NombreUnites);

        return rapport;
    }

    // ============================================================
    // CONSTRUCTION D'UN BIEN IMMOBILIER
    // ============================================================

    private static BienPatrimoineDto ConstruireBienDto(
        BienImmobilier bien,
        DateTime dateReference)
    {
        var dto = new BienPatrimoineDto
        {
            BienId = bien.Id,
            Reference = bien.Reference,
            Nom = bien.Nom,
            Type = bien.Type.ToString(),
            Adresse = bien.Adresse,
            Ville = bien.Ville,
            Quartier = bien.Quartier,
            Superficie = bien.Superficie
        };

        foreach (var unite in bien.UnitesLocatives)
        {
            var uniteDto = ConstruireUniteDto(
                unite,
                dateReference);

            dto.Unites.Add(uniteDto);

            dto.NombreUnites++;

            if (uniteDto.EstLouee)
            {
                dto.NombreLouees++;

                if (uniteDto.ContratActif is not null)
                {
                    dto.TotalLoyersMensuels +=
                        uniteDto.ContratActif.MontantLoyer;

                    dto.TotalChargesMensuelles +=
                        uniteDto.ContratActif.MontantChargesLocatives;

                    dto.TotalCautions +=
                        uniteDto.ContratActif.MontantCaution;
                }
            }

            switch (uniteDto.Statut)
            {
                case 1:
                    dto.NombreDisponibles++;
                    break;

                case 3:
                    dto.NombreReservees++;
                    break;

                case 4:
                    dto.NombreEnTravaux++;
                    break;
            }

            // Les loyers et charges potentiels concernent
            // uniquement les unités disponibles.
            if (uniteDto.Statut == 1 && !uniteDto.EstLouee)
            {
                dto.TotalLoyersPotentiels +=
                    uniteDto.LoyerPotentiel;

                dto.TotalChargesPotentielles +=
                    uniteDto.ChargesPotentielles;
            }
        }

        dto.TauxOccupation = CalculerTauxOccupation(
            dto.NombreLouees,
            dto.NombreUnites);

        return dto;
    }

    // ============================================================
    // CONSTRUCTION D'UNE UNITÉ LOCATIVE
    // ============================================================

    private static UnitePatrimoineDto ConstruireUniteDto(
        UniteLocative unite,
        DateTime dateReference)
    {
        var contrats = unite.Contrats ?? [];

        var contratActif = contrats
            .Where(c => EstContratActif(c, dateReference))
            .OrderByDescending(c => c.DateDebut)
            .FirstOrDefault();

        var dernierContratInactif = contrats
            .Where(c => EstContratInactifAlaDate(c, dateReference))
            .OrderByDescending(c =>
                c.DateResiliation ?? (DateTime?)c.DateFin)
            .ThenByDescending(c => c.DateDebut)
            .FirstOrDefault();

        var aUnContratEnAttente = contrats.Any(c =>
            c.Statut == StatutContrat.EnAttente);

        var dto = new UnitePatrimoineDto
        {
            UniteId = unite.Id,
            Reference = unite.Reference,
            TypeUnite = unite.Type.ToString(),
            Superficie = unite.Superficie,

            Statut = (int)unite.Statut,
            LibelleStatut = ObtenirLibelleStatutUnite(
                (int)unite.Statut),

            EstLouee = contratActif is not null,
            AUnContratEnAttente = aUnContratEnAttente,

            LoyerPotentiel = unite.Loyer,
            ChargesPotentielles =
                unite.ChargesLocativesMensuelles ?? 0m,

            ContratActif = contratActif is null
                ? null
                : ConstruireContratDto(
                    contratActif,
                    dateReference),

            DernierContratInactif = dernierContratInactif is null
                ? null
                : ConstruireContratDto(
                    dernierContratInactif,
                    dateReference)
        };

        // Durée de vacance calculée uniquement pour une unité
        // disponible ayant déjà connu un contrat terminé.
        if (dto.Statut == 1 &&
            !dto.EstLouee &&
            dernierContratInactif is not null)
        {
            DateTime? dateFinOccupation =
                dernierContratInactif.DateResiliation
                ?? (DateTime?)dernierContratInactif.DateFin;

            if (dateFinOccupation.HasValue)
            {
                dto.NombreJoursVacance = Math.Max(
                    0,
                    (dateReference.Date -
                     dateFinOccupation.Value.Date).Days);
            }
        }

        return dto;
    }

    // ============================================================
    // CONSTRUCTION D'UN CONTRAT
    // ============================================================

    private static ContratPatrimoineDto ConstruireContratDto(
        Contrat contrat,
        DateTime dateReference)
    {
        DateTime? dateFin = contrat.DateFin;

        int? joursAvantExpiration = null;

        if (dateFin.HasValue &&
            dateFin.Value.Date >= dateReference.Date)
        {
            joursAvantExpiration =
                (dateFin.Value.Date - dateReference.Date).Days;
        }

        return new ContratPatrimoineDto
        {
            ContratId = contrat.Id,
            Reference = contrat.Reference,

            LocataireNom = contrat.Locataire?.Nom ?? string.Empty,
            LocatairePrenom = contrat.Locataire?.Prenom ?? string.Empty,
            LocataireTelephone = contrat.Locataire?.Telephone ?? string.Empty,

            DateDebut = contrat.DateDebut,
            DateFin = dateFin,
            DateResiliation = contrat.DateResiliation,

            MontantLoyer = contrat.MontantLoyer,
            MontantChargesLocatives =
                contrat.MontantChargesLocatives ?? 0m,
            MontantCaution = contrat.MontantCaution,

            Statut = (int)contrat.Statut,
            LibelleStatut = contrat.Statut.ToString(),

            NombreJoursAvantExpiration = joursAvantExpiration
        };
    }

    // ============================================================
    // RÈGLES DE VALIDITÉ DES CONTRATS
    // ============================================================

    private static bool EstContratActif(
        Contrat contrat,
        DateTime dateReference)
    {
        DateTime? dateFin = contrat.DateFin;

        return contrat.Statut == StatutContrat.Actif
            && contrat.DateDebut.Date <= dateReference.Date
            && dateFin.HasValue
            && dateFin.Value.Date >= dateReference.Date
            && (!contrat.DateResiliation.HasValue ||
                contrat.DateResiliation.Value.Date > dateReference.Date);
    }

    private static bool EstContratInactifAlaDate(
        Contrat contrat,
        DateTime dateReference)
    {
        if (contrat.Statut == StatutContrat.Expire)
        {
            DateTime? dateFin = contrat.DateFin;

            return dateFin.HasValue &&
                   dateFin.Value.Date <= dateReference.Date;
        }

        if (contrat.Statut == StatutContrat.Resilie)
        {
            DateTime? dateInactivite =
                contrat.DateResiliation ??
                (DateTime?)contrat.DateFin;

            return dateInactivite.HasValue &&
                   dateInactivite.Value.Date <= dateReference.Date;
        }

        return false;
    }

    // ============================================================
    // LIBELLÉS DES STATUTS DES UNITÉS
    // ============================================================

    private static string ObtenirLibelleStatutUnite(int statut)
    {
        return statut switch
        {
            1 => "Disponible",
            2 => "Louée",
            3 => "Réservée",
            4 => "En travaux",
            _ => "Statut inconnu"
        };
    }

    // ============================================================
    // CALCUL DU TAUX D'OCCUPATION
    // ============================================================

    private static decimal CalculerTauxOccupation(
        int nombreLouees,
        int nombreUnites)
    {
        if (nombreUnites == 0)
            return 0m;

        return Math.Round(
            nombreLouees * 100m / nombreUnites,
            2);
    }
}
